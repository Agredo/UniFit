using UniFit.Models.Exercises;
using UniFit.Models.Training;
using UniFit.Motion;

namespace UniFit.Services.Training;

/// <summary>Guesses how long a workout takes.</summary>
public interface IWorkoutTimeEstimator
{
    /// <summary>The same for everybody.</summary>
    double SecondsOf(IEnumerable<WorkoutStep> steps);

    /// <summary>Follows how long earlier workouts really took.</summary>
    /// <param name="workout">The workout to estimate.</param>
    /// <param name="records">What the user has done so far, newest first.</param>
    double SecondsOf(Workout workout, IReadOnlyList<WorkoutRecord> records);

    int MinutesOf(Workout workout, IReadOnlyList<WorkoutRecord> records);
}

/// <summary>
/// Counts repetitions in the pace of the animation, the breaks, and some time to get ready. The rest is up to the
/// user: with a few workouts done, the estimate moves to what they needed. The numbers here are our own assumptions.
/// </summary>
public sealed class WorkoutTimeEstimator(IMotionCatalog motions) : IWorkoutTimeEstimator
{
    private const double UsualSecondsPerRepetition = 3;

    // Find the position, take the weight, and tell the app afterwards that the set is done.
    private const double SecondsToGetReady = 10;

    private const int SecondSide = 2;
    private const int RecentWorkouts = 5;
    private const int WorkoutsToLearnFrom = 3;
    private const double SlowestPace = 1.6;
    private const double FastestPace = .7;

    // Further away nobody has trained like that. Somebody tapped through the workout, or forgot to end it.
    private const double Implausible = 3;

    public double SecondsOf(IEnumerable<WorkoutStep> steps) => steps.Sum(step => WorkOf(step) + step.RestAfterSeconds);

    public double SecondsOf(Workout workout, IReadOnlyList<WorkoutRecord> records) => SecondsOf(workout.Steps) * PaceOf(records);

    public int MinutesOf(Workout workout, IReadOnlyList<WorkoutRecord> records) =>
        Math.Max(1, (int)Math.Round(SecondsOf(workout, records) / 60));

    private double WorkOf(WorkoutStep step)
    {
        var amount = step.PlannedAmount ?? step.Amount;
        if (step.Unit == MeasureUnit.Seconds)
        {
            return amount; // Starts by itself after the break.
        }

        var ready = step.Side == SecondSide ? 0 : SecondsToGetReady;
        return ready + (amount * (motions.Find(step.ExerciseId)?.Duration ?? UsualSecondsPerRepetition));
    }

    /// <summary>1 means exactly as estimated, 1.2 a fifth longer.</summary>
    private static double PaceOf(IReadOnlyList<WorkoutRecord> records)
    {
        var paces = records
            .Where(record => record is { IsPartial: false, EstimatedSeconds: > 0 })
            .Select(record => record.DurationSeconds / (double)record.EstimatedSeconds)
            .Where(pace => pace is > 1 / Implausible and < Implausible)
            .Take(RecentWorkouts)
            .Order()
            .ToList();
        return paces.Count < WorkoutsToLearnFrom ? 1 : Math.Clamp(paces[paces.Count / 2], FastestPace, SlowestPace);
    }
}
