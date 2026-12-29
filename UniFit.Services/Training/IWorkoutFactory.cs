using UniFit.Models.Plans;
using UniFit.Models.Training;

namespace UniFit.Services.Training;

public interface IWorkoutFactory
{
    /// <summary>A few sets of one exercise.</summary>
    Workout FromExercise(string exerciseId);

    /// <summary>The workout as it is written in the plan, without looking at the user. Good for estimates.</summary>
    Workout FromPlan(TrainingPlan plan, PlanWorkout workout);

    /// <summary>The workout as this user should do it.</summary>
    /// <param name="plan">The plan the workout belongs to.</param>
    /// <param name="workout">One of the plan's workouts.</param>
    /// <param name="targets">One per exercise, see <see cref="IWorkoutPlanner"/>.</param>
    Workout FromTargets(TrainingPlan plan, PlanWorkout workout, IReadOnlyList<ExerciseTarget> targets);
}
