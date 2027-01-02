using UniFit.Models.Training;

namespace UniFit.Services.Feedback;

/// <summary>Haptic and spoken hints, so nobody has to look at the screen in a plank.</summary>
public interface ICueService
{
    /// <param name="step">The set that begins.</param>
    /// <param name="isAnnounced">There was a break before it, and <see cref="RestStarted"/> has said what comes.</param>
    void StepStarted(WorkoutStep step, bool isAnnounced);

    /// <summary>The break is the time to say what comes next and what to look out for.</summary>
    void RestStarted(WorkoutStep next);

    void CountdownTick();
    void SetFinished();
    void WorkoutFinished();

    /// <summary>Nobody is listening any more.</summary>
    void Stop();
}
