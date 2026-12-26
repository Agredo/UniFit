using UniFit.Models.Profile;
using UniFit.Models.Training;
using UniFit.Services.Time;

namespace UniFit.Services.Gamification;

/// <summary>Runs of weeks in which the weekly target was reached. Rest days never break them.</summary>
public static class WeekCalendar
{
    private const int DaysPerWeek = 7;

    /// <summary>A number per calendar week, starting on Monday.</summary>
    public static int WeekOf(int day) => DateOnly.FromDayNumber(day).MondayNumber() / DaysPerWeek;

    public static int TrainingDaysInWeekOf(IEnumerable<WorkoutRecord> records, int day) =>
        records.Where(record => WeekOf(record.Day) == WeekOf(day)).Select(record => record.Day).Distinct().Count();

    public static (int Current, int Best) StreaksOf(IEnumerable<WorkoutRecord> records, int today)
    {
        var reached = records
            .GroupBy(record => WeekOf(record.Day))
            .Where(week => week.Select(record => record.Day).Distinct().Count() >= TargetOf(week.OrderBy(record => record.FinishedAtUnixSeconds).Last()))
            .Select(week => week.Key)
            .ToHashSet();

        // The running week is still open, so it does not break the streak yet.
        var week = WeekOf(today);
        var current = LengthUntil(reached, reached.Contains(week) ? week : week - 1);
        return (current, reached.Select(last => LengthUntil(reached, last)).DefaultIfEmpty().Max());
    }

    private static int TargetOf(WorkoutRecord record) => record.WeeklyTarget > 0 ? record.WeeklyTarget : UserProfile.DefaultWeeklyTarget;

    private static int LengthUntil(HashSet<int> weeks, int last)
    {
        var length = 0;
        while (weeks.Contains(last - length))
        {
            length++;
        }

        return length;
    }
}
