using UniFit.Models.Training;

namespace UniFit.Services.Gamification;

/// <summary>
/// Points reward showing up, not training as much as possible: they are capped per day, so a second
/// or an endless workout brings nothing extra.
/// </summary>
public static class PointRules
{
    public const int PerDayMaximum = 40;

    private const int PerWorkout = 10;
    private const int PerLevelStep = 50;

    public static int PointsOf(IEnumerable<WorkoutRecord> records) =>
        records.GroupBy(record => record.Day)
            .Sum(day => Math.Min(PerDayMaximum, day.Sum(record => PerWorkout + (record.DurationSeconds / 60))));

    /// <summary>Points needed for a level: 0, 100, 300, 600, 1000 and so on.</summary>
    public static int PointsForLevel(int level) => PerLevelStep * (level - 1) * level;

    public static int LevelOf(int points)
    {
        var level = 1;
        while (points >= PointsForLevel(level + 1))
        {
            level++;
        }

        return level;
    }
}
