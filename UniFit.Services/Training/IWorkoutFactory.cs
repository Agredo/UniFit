using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;

namespace UniFit.Services.Training;

public interface IWorkoutFactory
{
    Workout FromPrescription(Goal goal, Prescription prescription);

    /// <summary>A few sets of one exercise.</summary>
    Workout FromExercise(string exerciseId);

    /// <param name="plan">The plan the workout belongs to.</param>
    /// <param name="workout">One of the plan's workouts.</param>
    /// <param name="week">Week in the plan, starting at 0. Raises the amounts.</param>
    Workout FromPlan(TrainingPlan plan, PlanWorkout workout, int week);
}
