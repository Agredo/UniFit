using UniFit.Models.Plans;
using UniFit.Models.Training;

namespace UniFit.Services.Plans;

/// <param name="Next">The workout that comes next, already with this week's amounts.</param>
public sealed record ActivePlanDay(TrainingPlan Plan, ActivePlan State, Workout Next, int Week, bool DoneToday, bool IsCompleted);

public interface IPlanService
{
    /// <summary>Own plans first, then the built-in ones from easy to hard.</summary>
    Task<IReadOnlyList<TrainingPlan>> GetPlansAsync();

    Task<TrainingPlan?> FindAsync(string id);
    bool IsUserPlan(string id);

    /// <summary>Creates the plan when it has no id yet, otherwise replaces it. Returns the id.</summary>
    Task<string> SaveUserPlanAsync(TrainingPlan plan);

    /// <summary>Also ends the plan when it is the active one.</summary>
    Task DeleteUserPlanAsync(string id);

    Task<ActivePlanDay?> GetActiveAsync();
    Task ActivateAsync(string planId);
    Task DeactivateAsync();
    Task WorkoutCompletedAsync(string planId);

    /// <summary>Rough length of a workout in minutes.</summary>
    int EstimateMinutes(Workout workout);

    double EstimateSeconds(Workout workout);
}
