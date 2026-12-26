using UniFit.Models.Goals;
using UniFit.Services.Gamification;

namespace UniFit.Services.Training;

/// <summary>Stores the finished workout and moves the goal or plan behind it forward.</summary>
public interface IWorkoutCompletionService
{
    /// <returns>What the workout brought, or null when there was nothing to store.</returns>
    Task<WorkoutReward?> CompleteAsync(IWorkoutRunner runner, Effort effort);
}
