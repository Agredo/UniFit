using UniFit.Models.Exercises;

namespace UniFit.Services.Goals;

/// <summary>Round numbers on the way to a far target. They are for motivation and not from a study.</summary>
public static class Milestones
{
    private static readonly int[] Repetitions = [5, 10, 15, 20, 25, 30, 40, 50, 60, 75, 100, 125, 150, 200, 250, 300, 400, 500, 750];
    private static readonly int[] Seconds = [10, 20, 30, 45, 60, 90, 120, 180, 240, 300, 420, 600];

    /// <returns>The next one between the best set and the target, or null when the target itself comes next.</returns>
    public static int? Next(int best, int target, MeasureUnit unit) =>
        StepsOf(unit).Where(step => step > best && step < target).Select(step => (int?)step).FirstOrDefault();

    /// <summary>A target that is worth some weeks of training.</summary>
    /// <param name="best">What works today, or null when nobody knows.</param>
    /// <param name="level">Difficulty of the exercise, 1 to 3.</param>
    /// <param name="unit">Repetitions or seconds.</param>
    public static int SuggestTarget(int? best, int level, MeasureUnit unit)
    {
        var steps = StepsOf(unit);
        if (best is { } known)
        {
            return steps.FirstOrDefault(step => step >= known * 1.5, steps[^1]);
        }

        return (unit, level) switch
        {
            (MeasureUnit.Seconds, <= 1) => 60,
            (MeasureUnit.Seconds, 2) => 45,
            (MeasureUnit.Seconds, _) => 30,
            (_, <= 1) => 30,
            (_, 2) => 20,
            _ => 10,
        };
    }

    private static int[] StepsOf(MeasureUnit unit) => unit == MeasureUnit.Seconds ? Seconds : Repetitions;
}
