using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;

namespace UniFit.Services.Training;

/// <summary>Where the numbers for an exercise come from.</summary>
public enum TargetSource
{
    /// <summary>The plan says so, for example how long to hold a stretch.</summary>
    Fixed,

    /// <summary>One of the user's goals.</summary>
    Goal,

    /// <summary>What the user did last time.</summary>
    History,

    /// <summary>What the user entered.</summary>
    Known,

    /// <summary>Nobody knows yet. The first set shows it.</summary>
    Measured,
}

/// <summary>What the user should do for one exercise of a plan.</summary>
/// <param name="ExerciseId">Can be an easier variation while the goal is still too hard.</param>
/// <param name="Amount">Per set, and per side for one-sided exercises. Only a guess while it is measured.</param>
/// <param name="Kilograms">Weight of one implement, or null without one.</param>
/// <param name="PlannedAmount">What the plan asks for, while <paramref name="Amount"/> is only a guess.</param>
/// <param name="IsOwnWeight">The user said which weight to begin with. How many work with it is still measured.</param>
public sealed record ExerciseTarget(
    string ExerciseId,
    MeasureUnit Unit,
    bool PerSide,
    int Sets,
    int Amount,
    double? Kilograms,
    TargetSource Source,
    Goal? Goal = null,
    DayKind? Kind = null,
    LoadKind Load = LoadKind.None,
    int? PlannedAmount = null,
    bool IsOwnWeight = false)
{
    public bool IsMeasured => Source == TargetSource.Measured;

    public bool IsTest => Kind == DayKind.Test;
}

/// <summary>Everything that is known about the user, read once for a whole page.</summary>
/// <param name="Records">Newest first.</param>
public sealed record TrainingState(IReadOnlyList<Goal> Goals, IReadOnlyList<WorkoutRecord> Records, Inventory Inventory, DateOnly Today)
{
    private const int DaysToRecover = 2;

    /// <summary>The next day with recovered muscles, to show what comes next instead of an easy day in between.</summary>
    public TrainingState Rested() =>
        this with { Today = DateOnly.FromDayNumber(Math.Max(Today.DayNumber, Records.Select(record => record.Day).DefaultIfEmpty(0).Max() + DaysToRecover)) };
}

/// <summary>Fits a plan to the user: goals, earlier workouts and the weights at home decide about the numbers.</summary>
public interface IWorkoutPlanner
{
    Task<TrainingState> LoadAsync();

    /// <returns>One per exercise of the workout, in the same order.</returns>
    IReadOnlyList<ExerciseTarget> TargetsOf(TrainingPlan plan, PlanWorkout workout, TrainingState state);

    Workout Build(TrainingPlan plan, PlanWorkout workout, TrainingState state);
}
