using UniFit.Models.Training;

namespace UniFit.Services.Feedback;

/// <summary>Haptic and spoken hints, so nobody has to look at the screen in a plank.</summary>
public interface ICueService
{
    void StepStarted(WorkoutStep step);
    void CountdownTick();
    void SetFinished();
    void WorkoutFinished();
}
