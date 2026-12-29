using UniFit.Models.Exercises;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class WorkoutPresenter(
    IExerciseService exercises,
    IDisplayTextService texts,
    ILocalizationService localization) : IWorkoutPresenter
{
    public WorkoutView Describe(IWorkoutRunner runner)
    {
        var workout = runner.Workout;
        var isResting = runner.Phase == WorkoutPhase.Resting;

        // In a break the next exercise is shown, so there is time to get into position.
        var step = isResting ? runner.NextStep : runner.Step;
        if (workout is null || step is null)
        {
            return new WorkoutView(string.Empty, string.Empty, 0, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, [], [], 0, false, false, false, false, false, false, string.Empty, false, [], null, string.Empty);
        }

        var exercise = exercises.Get(step.ExerciseId);
        var isTimed = step.Unit == MeasureUnit.Seconds;
        var isFinished = runner.Phase == WorkoutPhase.Finished;

        return new WorkoutView(
            workout.Title,
            localization.Format("Workout_Step", Math.Min(runner.StepIndex + 1, workout.Steps.Count), workout.Steps.Count),
            isFinished ? 1 : runner.Results.Count / (double)workout.Steps.Count,
            exercise.Id,
            exercises.NameOf(exercise.Id),
            SetText(step),
            runner.Phase switch
            {
                WorkoutPhase.Resting or WorkoutPhase.Timing => texts.Clock(runner.Seconds),
                WorkoutPhase.Finished => texts.Clock(runner.ElapsedSeconds),
                _ when step is { IsOpenEnded: true, IsMeasuring: true } => localization["Workout_Measure"],
                _ when step.IsOpenEnded => localization["Workout_Max"],
                _ => texts.Amount(step.Amount, step.Unit),
            },
            Hint(runner.Phase, step, exercise),
            !isResting && runner.NextStep is { } next && !isFinished
                ? localization.Format("Workout_Next", exercises.NameOf(next.ExerciseId))
                : string.Empty,
            exercise.PrimaryMuscles,
            exercise.SecondaryMuscles,
            step.Amount,
            ShowAmount: runner.Phase == WorkoutPhase.Ready && !isTimed,
            ShowFeel: runner.Phase == WorkoutPhase.Ready && !isTimed && step is { IsMeasuring: true, Kilograms: not null },
            ShowStartTimer: runner.Phase == WorkoutPhase.Ready && isTimed,
            ShowStopTimer: runner.Phase == WorkoutPhase.Timing,
            ShowRest: isResting,
            ShowPause: runner.Phase is WorkoutPhase.Resting or WorkoutPhase.Timing,
            PauseText: localization[runner.IsPaused ? "Common_Continue" : "Workout_Pause"],
            IsFinished: isFinished,
            Weights: isFinished || runner.Phase == WorkoutPhase.Timing ? [] : WeightsOf(workout, exercise),
            Kilograms: step.Kilograms,
            PlateText: workout.Loads.TryGetValue(exercise.Id, out var options) && options.FirstOrDefault(option => option.Kilograms == step.Kilograms) is { } chosen
                ? texts.Plates(chosen)
                : string.Empty);
    }

    private IReadOnlyList<WeightChoice> WeightsOf(Workout workout, Exercise exercise) =>
        workout.Loads.TryGetValue(exercise.Id, out var options)
            ? options.Select(option => new WeightChoice(option.Kilograms, texts.Weight(option.Kilograms, exercise.Load))).ToList()
            : [];

    private string SetText(WorkoutStep step)
    {
        var set = localization.Format("Workout_Set", step.SetNumber, step.SetCount);
        return step.Side == 0 ? set : $"{set} · {localization[$"Workout_Side{step.Side}"]}";
    }

    private string Hint(WorkoutPhase phase, WorkoutStep step, Exercise exercise) => phase switch
    {
        WorkoutPhase.Resting => localization["Workout_Rest"],
        WorkoutPhase.Finished => localization["Workout_EffortQuestion"],
        _ when step is { IsMeasuring: true, Kilograms: not null } => localization["Workout_MeasureWeight"],
        _ when step.IsMeasuring => localization.Format(step.Unit == MeasureUnit.Seconds ? "Workout_MeasureSeconds" : "Workout_MeasureReps", RepProgression.ReserveOf(step.Unit)),
        _ when step.IsOpenEnded => localization["DayHint_Test"],
        _ => localization.Format("Workout_Mistake", localization.Pick(exercise.Mistake) ?? string.Empty),
    };
}
