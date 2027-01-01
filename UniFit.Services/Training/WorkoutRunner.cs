using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Feedback;
using UniFit.Services.Time;

namespace UniFit.Services.Training;

/// <summary>
/// State machine of a running workout. Times are measured against the clock instead of counting
/// ticks, so a countdown stays right when the app was in the background.
/// </summary>
public sealed class WorkoutRunner : IWorkoutRunner
{
    private const int CountdownCueSeconds = 3;
    private const double NoticeablyHeavier = 1.2;

    private readonly ITicker ticker;
    private readonly TimeProvider time;
    private readonly ICueService cues;
    private readonly List<int> results = [];

    private DateTimeOffset startedAt;
    private DateTimeOffset phaseStartedAt;
    private DateTimeOffset phaseEndsAt;
    private DateTimeOffset? pausedAt;

    public WorkoutRunner(ITicker ticker, TimeProvider time, ICueService cues)
    {
        this.ticker = ticker;
        this.time = time;
        this.cues = cues;
        ticker.Tick += OnTick;
    }

    public event EventHandler? Changed;

    public Workout? Workout { get; private set; }
    public WorkoutPhase Phase { get; private set; }
    public int StepIndex { get; private set; }
    public int Seconds { get; private set; }
    public int ElapsedSeconds { get; private set; }
    public bool IsPaused => pausedAt is not null;
    public IReadOnlyList<int> Results => results;

    public WorkoutStep? Step => Workout is { } workout && StepIndex < workout.Steps.Count ? workout.Steps[StepIndex] : null;

    public WorkoutStep? NextStep => Workout is { } workout && StepIndex + 1 < workout.Steps.Count ? workout.Steps[StepIndex + 1] : null;

    private DateTimeOffset Now => pausedAt ?? time.GetUtcNow();

    public void Start(Workout workout, bool needsPreparation = false)
    {
        if (workout.Steps.Count == 0)
        {
            throw new ArgumentException("A workout needs at least one step.", nameof(workout));
        }

        ticker.Stop();
        pausedAt = null;
        results.Clear();
        Workout = workout;
        StepIndex = 0;
        ElapsedSeconds = 0;
        Enter(WorkoutPhase.Preparing);
        if (!needsPreparation)
        {
            Begin();
        }
    }

    public void Begin()
    {
        if (Phase != WorkoutPhase.Preparing)
        {
            return;
        }

        pausedAt = null;
        startedAt = Now;
        Enter(WorkoutPhase.Ready);
        cues.StepStarted(Step!, isAnnounced: false);
    }

    public void StartTimer()
    {
        if (Phase != WorkoutPhase.Ready || Step is not { Unit: MeasureUnit.Seconds } step)
        {
            return;
        }

        Resume();
        phaseStartedAt = Now;
        phaseEndsAt = step.IsOpenEnded ? DateTimeOffset.MaxValue : phaseStartedAt.AddSeconds(step.Amount);
        Seconds = step.IsOpenEnded ? 0 : step.Amount;
        Enter(WorkoutPhase.Timing);
        ticker.Start();
    }

    public void CompleteSet(int amount, Effort? feel = null)
    {
        if (Phase is WorkoutPhase.Ready or WorkoutPhase.Timing)
        {
            Resume();
            FinishStep(Math.Max(0, amount), feel);
        }
    }

    public void StopTimer()
    {
        if (Phase == WorkoutPhase.Timing)
        {
            Resume();
            FinishStep(HeldSeconds());
        }
    }

    public void SetWeight(double kilograms)
    {
        // During a break the finished set keeps its weight.
        var first = Phase == WorkoutPhase.Resting ? StepIndex + 1 : StepIndex;
        if (Phase == WorkoutPhase.Finished || Workout is not { } workout || first >= workout.Steps.Count || workout.Steps[first].Kilograms == kilograms)
        {
            return;
        }

        var exerciseId = workout.Steps[first].ExerciseId;
        Workout = workout with
        {
            Steps = workout.Steps.Select((step, index) => index >= first && step.ExerciseId == exerciseId ? step with { Kilograms = kilograms } : step).ToList(),
        };
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SkipRest()
    {
        if (Phase == WorkoutPhase.Resting)
        {
            Resume();
            Advance();
        }
    }

    public void ExtendRest(int seconds)
    {
        if (Phase == WorkoutPhase.Resting)
        {
            phaseEndsAt = phaseEndsAt.AddSeconds(seconds);
            Seconds = RemainingSeconds();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Pause()
    {
        if (Phase is WorkoutPhase.Idle or WorkoutPhase.Finished || IsPaused)
        {
            return;
        }

        pausedAt = Now;
        ticker.Stop();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Resume()
    {
        if (pausedAt is not { } since)
        {
            return;
        }

        // Everything moves by the length of the pause, so it counts neither as break nor as training.
        var pause = time.GetUtcNow() - since;
        pausedAt = null;
        startedAt += pause;
        if (Phase is WorkoutPhase.Timing or WorkoutPhase.Resting)
        {
            phaseStartedAt += pause;
            phaseEndsAt = phaseEndsAt == DateTimeOffset.MaxValue ? phaseEndsAt : phaseEndsAt + pause;
            ticker.Start();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void FinishEarly()
    {
        if (results.Count > 0 && Phase is not (WorkoutPhase.Idle or WorkoutPhase.Finished))
        {
            Resume();
            ticker.Stop();
            Finish();
        }
    }

    public void Cancel()
    {
        ticker.Stop();
        pausedAt = null;
        Workout = null;
        results.Clear();
        StepIndex = 0;
        cues.Stop();
        Enter(WorkoutPhase.Idle);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (Phase is not (WorkoutPhase.Timing or WorkoutPhase.Resting) || Step is not { } step)
        {
            return;
        }

        var openEnded = Phase == WorkoutPhase.Timing && step.IsOpenEnded;
        var seconds = openEnded ? HeldSeconds() : RemainingSeconds();
        if (seconds == Seconds)
        {
            return;
        }

        Seconds = seconds;
        if (!openEnded && seconds is > 0 and <= CountdownCueSeconds)
        {
            cues.CountdownTick();
        }

        if (!openEnded && seconds == 0)
        {
            if (Phase == WorkoutPhase.Timing)
            {
                FinishStep(step.Amount);
            }
            else
            {
                Advance();
            }

            return;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void FinishStep(int amount, Effort? feel = null)
    {
        ticker.Stop();
        var step = Step!;
        results.Add(amount);
        if (step.IsMeasuring)
        {
            Learn(step, amount, feel);
        }

        if (NextStep is null)
        {
            Finish();
            return;
        }

        cues.SetFinished();
        if (step.RestAfterSeconds <= 0)
        {
            Advance(isAnnounced: false);
            return;
        }

        phaseEndsAt = Now.AddSeconds(step.RestAfterSeconds);
        Seconds = step.RestAfterSeconds;
        Enter(WorkoutPhase.Resting);
        cues.RestStarted(NextStep);
        ticker.Start();
    }

    /// <summary>Fits the sets that are still to come to what the measuring set has shown.</summary>
    private void Learn(WorkoutStep measured, int amount, Effort? feel)
    {
        if (measured.Kilograms is not { } kilograms)
        {
            // Both sides are measured, the weaker one counts.
            var weakest = Workout!.Steps.Zip(results).Where(done => done.First.IsMeasuring && done.First.ExerciseId == measured.ExerciseId).Min(done => done.Second);
            var next = RepProgression.FromMeasured(weakest);
            ChangeLater(measured, step => step.IsMeasuring ? step : step with { Amount = next });
            return;
        }

        var weights = Workout!.Loads.TryGetValue(measured.ExerciseId, out var options) ? options.Select(option => option.Kilograms).ToList() : [];
        var isTooHeavy = feel == Effort.Hard || amount < measured.Amount;
        var better = isTooHeavy
            ? weights.LastOrDefault(weight => weight < kilograms, kilograms)
            : feel == Effort.Easy ? weights.FirstOrDefault(weight => weight >= kilograms * NoticeablyHeavier, weights.LastOrDefault(weight => weight > kilograms, kilograms)) : kilograms;

        // Easy means that the right weight is not found yet, so the next set asks again.
        ChangeLater(measured, step => step with { Kilograms = better, IsMeasuring = !isTooHeavy && better > kilograms && step.SetNumber == measured.SetNumber + 1 && step.Side != 1 });
    }

    private void ChangeLater(WorkoutStep measured, Func<WorkoutStep, WorkoutStep> change) => Workout = Workout! with
    {
        Steps = Workout.Steps.Select((step, index) => index > StepIndex && step.ExerciseId == measured.ExerciseId ? change(step) : step).ToList(),
    };

    private void Finish()
    {
        ElapsedSeconds = (int)(Now - startedAt).TotalSeconds;
        Enter(WorkoutPhase.Finished);
        cues.WorkoutFinished();
    }

    private void Advance(bool isAnnounced = true)
    {
        ticker.Stop();
        StepIndex++;
        Seconds = 0;
        Enter(WorkoutPhase.Ready);
        cues.StepStarted(Step!, isAnnounced);

        // The break already was the countdown, so a timed set starts by itself.
        StartTimer();
    }

    private void Enter(WorkoutPhase phase)
    {
        Phase = phase;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private int HeldSeconds() => (int)(Now - phaseStartedAt).TotalSeconds;

    private int RemainingSeconds() => Math.Max(0, (int)Math.Ceiling((phaseEndsAt - Now).TotalSeconds));
}
