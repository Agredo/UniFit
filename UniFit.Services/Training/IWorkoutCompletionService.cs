using UniFit.Models.Goals;

namespace UniFit.Services.Training;

/// <summary>Stores the finished workout and moves the goal or plan behind it forward.</summary>
public interface IWorkoutCompletionService
{
    Task CompleteAsync(IWorkoutRunner runner, Effort effort);
}
