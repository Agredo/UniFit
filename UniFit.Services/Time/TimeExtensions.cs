namespace UniFit.Services.Time;

public static class TimeExtensions
{
    private const int DaysPerWeek = 7;

    public static DateOnly Today(this TimeProvider time) => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    /// <summary>Day number of the Monday that starts the week of <paramref name="day"/>.</summary>
    public static int MondayNumber(this DateOnly day) => day.DayNumber - (((int)day.DayOfWeek + DaysPerWeek - 1) % DaysPerWeek);
}
