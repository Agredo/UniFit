using UniFit.Models.Goals;
using UniFit.Models.Training;

namespace UniFit.Services.Training;

public enum WorkoutPhase
{
    Idle,

    /// <summary>Before the first set: time to get the weights ready. The clock does not run yet.</summary>
    Preparing,

    /// <summary>Waiting for the user: repetitions are done now, a timed set can be started.</summary>
    Ready,

    /// <summary>A timed set is running.</summary>
    Timing,
    Resting,
    Finished,
}

/// <summary>Leads through one workout at a time: sets, countdowns and breaks.</summary>
public interface IWorkoutRunner
{
    event EventHandler? Changed;

    Workout? Workout { get; }
    WorkoutPhase Phase { get; }
    int StepIndex { get; }
    WorkoutStep? Step { get; }
    WorkoutStep? NextStep { get; }

    /// <summary>Remaining seconds, or elapsed seconds in an open-ended timed set.</summary>
    int Seconds { get; }

    /// <summary>What was done per step so far.</summary>
    IReadOnlyList<int> Results { get; }

    int ElapsedSeconds { get; }

    /// <summary>True while the clock stands still.</summary>
    bool IsPaused { get; }

    /// <param name="workout">What to do.</param>
    /// <param name="needsPreparation">Waits for <see cref="Begin"/> before the first set.</param>
    void Start(Workout workout, bool needsPreparation = false);

    /// <summary>Everything is ready, the first set begins.</summary>
    void Begin();

    void StartTimer();

    /// <summary>Finishes a repetition set with the amount the user really did.</summary>
    /// <param name="amount">Repetitions.</param>
    /// <param name="feel">How a measuring set with a weight felt. The next set gets a weight that fits.</param>
    void CompleteSet(int amount, Effort? feel = null);

    /// <summary>Ends a timed set early; the seconds held so far count.</summary>
    void StopTimer();

    /// <summary>Changes the weight for the sets of this exercise that are still open.</summary>
    void SetWeight(double kilograms);

    void SkipRest();
    void ExtendRest(int seconds);

    /// <summary>Stops the clock of a break or a timed set. Any other action continues it.</summary>
    void Pause();
    void Resume();

    /// <summary>Ends the workout with the sets done so far. Needs at least one.</summary>
    void FinishEarly();

    void Cancel();
}
