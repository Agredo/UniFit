using UniFit.Models.Goals;
using UniFit.Models.Plans;

namespace UniFit.Services.Goals;

public static class GoalExtensions
{
    /// <summary>Nobody has entered or measured yet what the user can do.</summary>
    public static bool IsUnmeasured(this Goal goal) =>
        goal is { StartMax: 0, BestSet: 0, LastBuildDay: null, ReachedDay: null }
        && (goal.TargetKilograms is not null ? goal.BestKilograms <= 0 : goal.TestDue && goal.TrainingExerciseId == goal.ExerciseId);

    /// <summary>Whether training this exercise is training for the goal.</summary>
    public static bool Trains(this Goal goal, string exerciseId) => goal.ExerciseId == exerciseId || goal.TrainingExerciseId == exerciseId;

    /// <summary>Whether the plan works towards the goal. A plan with fixed numbers never does.</summary>
    public static bool IsIn(this Goal goal, TrainingPlan plan) =>
        plan.IsAdaptive() && plan.Workouts.SelectMany(workout => workout.Items).Any(item => goal.Trains(item.ExerciseId));
}
