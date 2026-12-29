using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;

namespace UniFit.Services.Training;

/// <param name="Day">Day of the session.</param>
/// <param name="Sets">What was planned and done per set. Planned is 0 for an open set. Both sides together are one set.</param>
/// <param name="Effort">How the workout felt.</param>
public sealed record RepSession(int Day, IReadOnlyList<(int Planned, int Done)> Sets, Effort? Effort)
{
    private const int Sides = 2;

    /// <returns>The latest session of an exercise without a weight, or null.</returns>
    public static RepSession? Last(IEnumerable<WorkoutRecord> newestFirst, Exercise exercise)
    {
        foreach (var record in newestFirst)
        {
            var sets = record.Sets.Where(set => set.ExerciseId == exercise.Id).ToList();
            var done = exercise.PerSide
                ? sets.Chunk(Sides).Where(sides => sides.Length == Sides).Select(sides => (sides[0].Prescribed, sides.Min(set => set.Done))).ToList()
                : sets.Select(set => (set.Prescribed, set.Done)).ToList();
            if (done.Any(set => set.Item2 > 0))
            {
                return new RepSession(record.Day, done, record.Effort);
            }
        }

        return null;
    }
}

/// <summary>
/// How exercises without a weight continue: more when it went well, less when it did not. The calendar plays no role.
/// All numbers are careful rules of thumb, not values from a study.
/// </summary>
public static class RepProgression
{
    /// <summary>A measuring set stops while so much would still be possible.</summary>
    public const int ReserveReps = 2;
    public const int ReserveSeconds = 10;

    private const double ShareOfMeasured = .75;
    private const double ShareOfMaximum = .65;
    private const double MissedBelow = .85;
    private const double SmallGrowth = .05;
    private const double LargeGrowth = .1;
    private const int SecondStep = 5;
    private const int MostReps = 30;
    private const int MostSeconds = 120;

    /// <summary>The next sets after a set that stopped shortly before the maximum.</summary>
    public static int FromMeasured(int done) => Share(done, ShareOfMeasured);

    /// <summary>The first sets of somebody who knows the maximum.</summary>
    public static int FromMaximum(int maximum) => Share(maximum, ShareOfMaximum);

    public static int ReserveOf(MeasureUnit unit) => unit == MeasureUnit.Seconds ? ReserveSeconds : ReserveReps;

    /// <param name="last">The latest session.</param>
    /// <param name="unit">Repetitions or seconds.</param>
    /// <param name="planned">The amount in the plan. Somebody who plans many repetitions may get there.</param>
    public static int Next(RepSession last, MeasureUnit unit, int planned)
    {
        var working = last.Sets.Where(set => set.Planned > 0).ToList();
        if (working.Count == 0)
        {
            return FromMeasured(last.Sets.Max(set => set.Done));
        }

        var goal = working.Max(set => set.Planned);
        var average = working.Average(set => set.Done);
        if (average < goal * MissedBelow)
        {
            return Math.Max(1, Math.Min(goal - 1, (int)Math.Round(average)));
        }

        var worst = working.Min(set => set.Done);
        if (worst < goal || last.Effort == Effort.Hard)
        {
            return goal;
        }

        var step = unit == MeasureUnit.Seconds ? SecondStep : 1;
        var growth = last.Effort == Effort.Easy ? Math.Max(2 * step, worst * LargeGrowth) : Math.Max(step, worst * SmallGrowth);
        var most = Math.Max(unit == MeasureUnit.Seconds ? MostSeconds : MostReps, planned);
        return Math.Max(worst, Math.Min(most, worst + (int)Math.Round(growth)));
    }

    private static int Share(int amount, double share) => Math.Max(1, (int)Math.Round(amount * share, MidpointRounding.AwayFromZero));
}
