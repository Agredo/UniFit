using UniFit.Models.Exercises;
using UniFit.Services.Statistics;

namespace UniFit.Services.Gamification;

public static class Achievements
{
    private const int BreakDays = 14;

    public static IReadOnlyList<Achievement> All { get; } =
    [
        new("Workouts", [1, 10, 50, 100, 250], context => context.Records.Count),
        new("Weeks", [2, 4, 12, 26, 52], context => context.BestWeekStreak),
        new("Reps", [100, 1000, 5000, 20000], context => Total(context, MeasureUnit.Reps)),
        new("Volume", [1000, 10000, 100000, 500000], context => (int)context.Records.SelectMany(record => record.Sets).Sum(set => ExerciseEffort.VolumeOf(set, context.Catalog.Get(set.ExerciseId)))),
        new("HoldMinutes", [5, 30, 120, 300], context => Total(context, MeasureUnit.Seconds) / 60),
        new("Variety", [5, 15, 30], context => context.Records.SelectMany(r => r.Sets).Where(s => s.Done > 0).Select(s => s.ExerciseId).Distinct().Count()),
        new("Balance", [3, 5, 6], MostCategoriesInOneWeek),
        new("Goals", [1, 3, 10], context => context.Records.Count(record => record.ReachedGoal)),
        new("Comeback", [1], context => context.Records.Zip(context.Records.Skip(1)).Count(pair => pair.Second.Day - pair.First.Day >= BreakDays)),
    ];

    private static int Total(AchievementContext context, MeasureUnit unit) =>
        context.Records.SelectMany(record => record.Sets).Where(set => set.Unit == unit).Sum(set => set.Done);

    private static int MostCategoriesInOneWeek(AchievementContext context) =>
        context.Records
            .GroupBy(record => WeekCalendar.WeekOf(record.Day))
            .Select(week => week.SelectMany(record => record.Sets).Where(set => set.Done > 0).Select(set => context.Catalog.Get(set.ExerciseId).Category).Distinct().Count())
            .DefaultIfEmpty()
            .Max();
}
