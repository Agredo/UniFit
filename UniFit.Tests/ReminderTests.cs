using UniFit.Data.Content;
using UniFit.Models.Goals;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Reminders;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class ReminderTests
{
    private readonly FakeTime time = new(); // Monday, 5 January 2026, 12:00
    private readonly MemoryRepository repository = new();
    private readonly FakeScheduler scheduler = new();
    private readonly LocalizationService localization = new(new FakeSettings());
    private readonly GoalService goals;
    private readonly WorkoutLogService log;
    private readonly ReminderService reminders;

    public ReminderTests()
    {
        var content = new ContentCatalog();
        var exercises = new ExerciseService(content, localization);
        log = new WorkoutLogService(repository, time);
        goals = new GoalService(repository, new ProgressionService(exercises), new WeightProgressionService(exercises), log, new EquipmentService(repository), exercises, time);
        var plans = new PlanService(content, repository, new WorkoutFactory(exercises, localization), time);
        reminders = new ReminderService(repository, scheduler, goals, plans, localization, time);
    }

    [Fact]
    public async Task A_daily_reminder_is_planned_ahead_from_today()
    {
        await reminders.AddAsync();
        Assert.Equal(ReminderService.MaximumPlanned, scheduler.Planned.Count);
        Assert.Equal(new DateTime(2026, 1, 5, 18, 0, 0), scheduler.Planned[0].At);
        Assert.Equal(new DateTime(2026, 1, 6, 18, 0, 0), scheduler.Planned[1].At);
    }

    [Fact]
    public async Task Only_chosen_days_and_future_times_count()
    {
        await reminders.SaveAsync(new Reminder { Hour = 8, Days = [DayOfWeek.Monday, DayOfWeek.Thursday] });
        Assert.Equal(new DateTime(2026, 1, 8, 8, 0, 0), scheduler.Planned[0].At);
        Assert.Equal(new DateTime(2026, 1, 12, 8, 0, 0), scheduler.Planned[1].At);
    }

    [Fact]
    public async Task Every_day_can_have_its_own_time()
    {
        var reminder = new Reminder
        {
            Hour = 18,
            Days = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Saturday],
            UsesDayTimes = true,
            DayTimes = [new DayTime { Day = DayOfWeek.Monday, Hour = 20, Minute = 15 }, new DayTime { Day = DayOfWeek.Saturday, Hour = 9 }],
        };
        await reminders.SaveAsync(reminder);
        Assert.Equal(
            [new DateTime(2026, 1, 5, 20, 15, 0), new DateTime(2026, 1, 7, 18, 0, 0), new DateTime(2026, 1, 10, 9, 0, 0)],
            scheduler.Planned.Take(3).Select(planned => planned.At));

        reminder.UsesDayTimes = false;
        await reminders.SaveAsync(reminder);
        Assert.All(scheduler.Planned, planned => Assert.Equal(18, planned.At.Hour));
    }

    [Fact]
    public async Task Today_is_skipped_once_everything_is_done()
    {
        await goals.CreateAsync(new GoalDraft("situp", 50, 20));
        await reminders.AddAsync();
        Assert.Equal(5, scheduler.Planned[0].At.Day);

        var goal = (await goals.GetTodayAsync())[0].Goal;
        await log.AddAsync(new WorkoutRecord { Day = DateOnly.FromDateTime(time.Now.Date).DayNumber, GoalId = goal.Id, Sets = [new SetRecord { ExerciseId = "situp", Done = 12 }] });
        await reminders.RefreshAsync();
        Assert.Equal(6, scheduler.Planned[0].At.Day);
    }

    [Fact]
    public async Task Switched_off_and_deleted_reminders_stay_silent()
    {
        var reminder = (await reminders.AddAsync())!;
        reminder.IsEnabled = false;
        await reminders.SaveAsync(reminder);
        Assert.Empty(scheduler.Planned);

        reminder.IsEnabled = true;
        await reminders.SaveAsync(reminder);
        Assert.NotEmpty(scheduler.Planned);
        await reminders.DeleteAsync(reminder.Id);
        Assert.Empty(scheduler.Planned);
    }

    [Fact]
    public async Task Nothing_is_saved_without_permission()
    {
        scheduler.IsAllowed = false;
        Assert.Null(await reminders.AddAsync());
        Assert.Empty(await reminders.GetAllAsync());
    }

    private sealed class FakeScheduler : INotificationScheduler
    {
        public bool IsAllowed { get; set; } = true;
        public IReadOnlyList<ScheduledNotification> Planned { get; private set; } = [];
        public Task<bool> RequestPermissionAsync() => Task.FromResult(IsAllowed);

        public Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications)
        {
            Planned = notifications;
            return Task.CompletedTask;
        }
    }
}
