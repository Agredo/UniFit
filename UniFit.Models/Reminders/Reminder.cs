namespace UniFit.Models.Reminders;

/// <summary>A time of day on chosen weekdays.</summary>
public sealed class Reminder : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Hour { get; set; } = 18;
    public int Minute { get; set; }
    public List<DayOfWeek> Days { get; set; } = [];
    public bool IsEnabled { get; set; } = true;
}
