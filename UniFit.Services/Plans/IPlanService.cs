using UniFit.Models.Plans;
using UniFit.Models.Training;

namespace UniFit.Services.Plans;

/// <param name="Next">The workout that comes next, already with this week's amounts.</param>
public sealed record ActivePlanDay(TrainingPlan Plan, ActivePlan State, Workout Next, int Week, bool DoneToday, bool IsCompleted);

public interface IPlanService
{
    IReadOnlyList<TrainingPlan> GetPlans(PlanCategory? category);
    TrainingPlan? Find(string id);
    Task<ActivePlanDay?> GetActiveAsync();
    Task ActivateAsync(string planId);
    Task DeactivateAsync();
    Task WorkoutCompletedAsync(string planId);

    /// <summary>Rough length of a workout in minutes.</summary>
    int EstimateMinutes(Workout workout);
}
