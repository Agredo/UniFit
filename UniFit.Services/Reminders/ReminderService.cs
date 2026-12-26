using System.Diagnostics;
using UniFit.Data.Repository;
using UniFit.Models.Reminders;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Plans;

namespace UniFit.Services.Reminders;

/// <summary>
/// Plans single notifications ahead instead of repeating ones. Only that way today's reminder can be
/// dropped after the workout is done. Every app start and every workout fills the list up again.
/// </summary>
public sealed class ReminderService : IReminderService, IDisposable
{
    /// <summary>iOS keeps at most 64 planned notifications per app.</summary>
    public const int MaximumPlanned = 60;

    private const int DaysPerWeek = 7;

    private readonly IRepository repository;
    private readonly INotificationScheduler scheduler;
    private readonly IGoalService goals;
    private readonly IPlanService plans;
    private readonly ILocalizationService localization;
    private readonly TimeProvider time;
    private readonly SemaphoreSlim gate = new(1, 1);

    public ReminderService(
        IRepository repository,
        INotificationScheduler scheduler,
        IGoalService goals,
        IPlanService plans,
        ILocalizationService localization,
        TimeProvider time)
    {
        this.repository = repository;
        this.scheduler = scheduler;
        this.goals = goals;
        this.plans = plans;
        this.localization = localization;
        this.time = time;
        localization.LanguageChanged += OnLanguageChanged;
    }

    public async Task<IReadOnlyList<Reminder>> GetAllAsync() =>
        (await repository.GetAllAsync<Reminder>()).OrderBy(r => r.Hour).ThenBy(r => r.Minute).ToList();

    public async Task<Reminder?> AddAsync()
    {
        var reminder = new Reminder { Days = [.. Enum.GetValues<DayOfWeek>()] };
        return await SaveAsync(reminder) ? reminder : null;
    }

    public async Task<bool> SaveAsync(Reminder reminder)
    {
        if (reminder.IsEnabled && !await scheduler.RequestPermissionAsync())
        {
            return false;
        }

        await repository.SaveAsync(reminder);
        await RefreshAsync();
        return true;
    }

    public async Task DeleteAsync(Guid id)
    {
        await repository.DeleteAsync<Reminder>(id);
        await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        await gate.WaitAsync();
        try
        {
            var reminders = await repository.GetAllAsync<Reminder>();
            await scheduler.ReplaceAllAsync(Plan(reminders, await IsTodayDoneAsync()));
        }
        catch (Exception exception)
        {
            // A reminder that cannot be planned must never break a finished workout or the start page.
            Trace.TraceWarning($"Reminders could not be planned: {exception}");
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        localization.LanguageChanged -= OnLanguageChanged;
        gate.Dispose();
    }

    private List<ScheduledNotification> Plan(IReadOnlyList<Reminder> reminders, bool isTodayDone)
    {
        var active = reminders.Where(reminder => reminder.IsEnabled && reminder.Days.Count > 0).ToList();
        if (active.Count == 0)
        {
            return [];
        }

        var now = time.GetLocalNow().DateTime;
        return Enumerable.Range(isTodayDone ? 1 : 0, MaximumPlanned * DaysPerWeek)
            .Select(offset => now.Date.AddDays(offset))
            .SelectMany(day => active
                .Where(reminder => reminder.Days.Contains(day.DayOfWeek))
                .Select(reminder => day.AddHours(reminder.Hour).AddMinutes(reminder.Minute)))
            .Where(at => at > now)
            .Distinct()
            .Order()
            .Take(MaximumPlanned)
            .Select((at, index) => new ScheduledNotification(index + 1, at, localization["Reminder_Title"], localization["Reminder_Text"]))
            .ToList();
    }

    private async Task<bool> IsTodayDoneAsync()
    {
        var today = await goals.GetTodayAsync();
        var plan = await plans.GetActiveAsync();

        // Without a goal or plan there is nothing to be done with, so the reminder still comes.
        var hasWork = today.Count > 0 || plan is not null;
        var isOpen = today.Any(goal => goal.Prescription is not null) || plan is { DoneToday: false, IsCompleted: false };
        return hasWork && !isOpen;
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => _ = RefreshAsync();
}
