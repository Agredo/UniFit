namespace UniFit.Models.Reminders;

/// <summary>A time of day on chosen weekdays.</summary>
public sealed class Reminder : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Hour { get; set; } = 18;
    public int Minute { get; set; }
    public List<DayOfWeek> Days { get; set; } = [];
    public bool IsEnabled { get; set; } = true;

    /// <summary>True when the days have times of their own. Otherwise <see cref="Hour"/> and <see cref="Minute"/> count for all.</summary>
    public bool UsesDayTimes { get; set; }

    /// <summary>Kept while <see cref="UsesDayTimes"/> is off, so nothing has to be entered twice.</summary>
    public List<DayTime> DayTimes { get; set; } = [];

    /// <summary>The time on this day. A day without its own time uses the general one.</summary>
    public TimeSpan TimeOn(DayOfWeek day) =>
        UsesDayTimes && DayTimes.Find(time => time.Day == day) is { } own
            ? new TimeSpan(own.Hour, own.Minute, 0)
            : new TimeSpan(Hour, Minute, 0);
}

public sealed class DayTime
{
    public DayOfWeek Day { get; set; }
    public int Hour { get; set; }
    public int Minute { get; set; }
}
