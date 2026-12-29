using System.Collections.ObjectModel;
using AgredoApplication.MVVM.Services.Abstractions.Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Reminders;
using UniFit.Services.Localization;
using UniFit.Services.Reminders;

namespace UniFit.ViewModels.Pages;

public partial class RemindersPageViewModel(
    IReminderService reminders,
    IDisplayTextService texts,
    ILocalizationService localization,
    ILauncher launcher) : PageViewModel
{
    [ObservableProperty]
    private bool isEmpty;

    /// <summary>The user turned notifications off for the app.</summary>
    [ObservableProperty]
    private bool isDenied;

    public ObservableCollection<ReminderRow> Reminders { get; } = [];

    public override async Task AppearingAsync()
    {
        var all = await reminders.GetAllAsync();
        Reminders.Clear();
        foreach (var reminder in all)
        {
            Reminders.Add(ToRow(reminder));
        }

        IsEmpty = Reminders.Count == 0;
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        var reminder = await reminders.AddAsync();
        IsDenied = reminder is null;
        if (reminder is not null)
        {
            Reminders.Add(ToRow(reminder));
            IsEmpty = false;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(ReminderRow row)
    {
        Reminders.Remove(row);
        IsEmpty = Reminders.Count == 0;
        await reminders.DeleteAsync(row.Reminder.Id);
    }

    [RelayCommand]
    private Task OpenSettingsAsync() => launcher.OpenAppSettingsAsync();

    private ReminderRow ToRow(Reminder reminder) => new(reminder, texts.Weekdays(), localization.Culture.DateTimeFormat.ShortTimePattern, SaveAsync);

    private async Task SaveAsync(ReminderRow row)
    {
        var allowed = await reminders.SaveAsync(row.Reminder);
        IsDenied = !allowed;
        if (!allowed)
        {
            row.IsEnabled = false;
        }
    }
}

/// <summary>One reminder. Every change is saved right away.</summary>
public partial class ReminderRow : ObservableObject
{
    private readonly Func<ReminderRow, Task> save;

    public ReminderRow(Reminder reminder, IReadOnlyList<WeekdayText> weekdays, string timeFormat, Func<ReminderRow, Task> save)
    {
        this.save = save;
        Reminder = reminder;
        TimeFormat = timeFormat;
        time = new TimeSpan(reminder.Hour, reminder.Minute, 0);
        isEnabled = reminder.IsEnabled;
        usesDayTimes = reminder.UsesDayTimes;
        Days = weekdays.Select(day => new ReminderDay(day, reminder.Days.Contains(day.Day), reminder.TimeOn(day.Day), timeFormat, SaveDayTime)).ToList();
    }

    public Reminder Reminder { get; }

    /// <summary>Decides on Windows between a 12 and a 24 hour clock, which does not follow the language by itself.</summary>
    public string TimeFormat { get; }

    public IReadOnlyList<ReminderDay> Days { get; }

    // Nullable, because the time picker's own property is.
    [ObservableProperty]
    private TimeSpan? time;

    [ObservableProperty]
    private bool isEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesOneTime))]
    private bool usesDayTimes;

    public bool UsesOneTime => !UsesDayTimes;

    partial void OnTimeChanged(TimeSpan? value)
    {
        if (value is { } chosen && (chosen.Hours != Reminder.Hour || chosen.Minutes != Reminder.Minute))
        {
            Reminder.Hour = chosen.Hours;
            Reminder.Minute = chosen.Minutes;
            _ = save(this);
        }
    }

    partial void OnIsEnabledChanged(bool value)
    {
        Reminder.IsEnabled = value;
        _ = save(this);
    }

    partial void OnUsesDayTimesChanged(bool value)
    {
        Reminder.UsesDayTimes = value;
        foreach (var day in Days)
        {
            day.Time = Reminder.TimeOn(day.Weekday.Day);
        }

        _ = save(this);
    }

    [RelayCommand]
    private Task ToggleDayAsync(ReminderDay day)
    {
        day.IsSelected = !day.IsSelected;
        Reminder.Days = Days.Where(d => d.IsSelected).Select(d => d.Weekday.Day).ToList();
        return save(this);
    }

    private void SaveDayTime(DayOfWeek day, TimeSpan chosen)
    {
        // Also called while the general time is only copied into the rows.
        if (!Reminder.UsesDayTimes || Reminder.TimeOn(day) == chosen)
        {
            return;
        }

        Reminder.DayTimes.RemoveAll(time => time.Day == day);
        Reminder.DayTimes.Add(new DayTime { Day = day, Hour = chosen.Hours, Minute = chosen.Minutes });
        _ = save(this);
    }
}

public partial class ReminderDay(WeekdayText weekday, bool isSelected, TimeSpan time, string timeFormat, Action<DayOfWeek, TimeSpan> save) : ObservableObject
{
    public WeekdayText Weekday { get; } = weekday;

    public string TimeFormat { get; } = timeFormat;

    [ObservableProperty]
    private bool isSelected = isSelected;

    [ObservableProperty]
    private TimeSpan? time = time;

    partial void OnTimeChanged(TimeSpan? value)
    {
        if (value is { } chosen)
        {
            save(Weekday.Day, new TimeSpan(chosen.Hours, chosen.Minutes, 0));
        }
    }
}
