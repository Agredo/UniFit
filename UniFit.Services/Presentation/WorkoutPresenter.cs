using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Equipment;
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
    private const int SecondSide = 2;

    public WorkoutView Describe(IWorkoutRunner runner)
    {
        var workout = runner.Workout;
        var isResting = runner.Phase == WorkoutPhase.Resting;
        var isPreparing = runner.Phase == WorkoutPhase.Preparing;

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
            isPreparing ? string.Empty : Position(workout, isResting ? runner.StepIndex + 1 : runner.StepIndex),
            isFinished ? 1 : runner.Results.Count / (double)workout.Steps.Count,
            exercise.Id,
            exercises.NameOf(exercise.Id),
            SetText(step),
            runner.Phase switch
            {
                WorkoutPhase.Preparing => string.Empty,
                WorkoutPhase.Resting or WorkoutPhase.Timing => texts.Clock(runner.Seconds),
                WorkoutPhase.Finished => texts.Clock(runner.ElapsedSeconds),
                _ when step is { IsOpenEnded: true, IsMeasuring: true } => localization["Workout_Measure"],
                _ when step.IsOpenEnded => localization["Workout_Max"],
                _ => texts.Amount(step.Amount, step.Unit),
            },
            Hint(runner.Phase, step, exercise),
            !isResting && !isPreparing && !isFinished && runner.NextStep is { } next
                ? NextText(next)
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
            Weights: isFinished || isPreparing || runner.Phase == WorkoutPhase.Timing ? [] : WeightsOf(workout, exercise),
            Kilograms: step.Kilograms,
            PlateText: isPreparing ? string.Empty : PlateText(workout, step, isResting ? runner.StepIndex : null),
            Bar: isResting || (runner.Phase == WorkoutPhase.Ready && runner.StepIndex == 0) ? BarPictureOf(workout, step) : null, // While there is time to change plates.
            Preparation: isPreparing ? Prepare(workout) : null);
    }

    private WorkoutPreparation Prepare(Workout workout)
    {
        var used = workout.Steps.Select(step => exercises.Get(step.ExerciseId)).Distinct().ToList();
        var weights = workout.Steps
            .Where(step => step.Kilograms is not null)
            .DistinctBy(step => step.ExerciseId)
            .GroupBy(step => (Bar: BarOf(step), step.Kilograms))
            .ToList();
        return new WorkoutPreparation(
            localization.Format("Prepare_Rounds", workout.Steps.Max(step => step.SetCount), used.Count),
            weights.Select(group =>
            {
                // A pair is enough for the exercises that need only one of the two.
                var step = group.FirstOrDefault(step => LoadOf(step) == LoadKind.Pair, group.First());
                var weight = texts.Weight(step.Kilograms!.Value, LoadOf(step));
                return new PreparedWeight(
                    group.Key.Bar == LoadKind.Single ? weight : $"{texts.Load(group.Key.Bar)}: {weight}",
                    string.Join(", ", group.Select(step => exercises.NameOf(step.ExerciseId))),
                    BarPictureOf(workout, step));
            }).ToList(),
            used.Any(exercise => exercise.Needs.Count > 0)
                ? localization.Format("Prepare_Needs", string.Join(", ", used.SelectMany(exercise => exercise.Needs).Distinct().Order().Select(type => localization[$"Equipment_{type}"])))
                : string.Empty,
            weights.Where(group => OptionOf(workout, group.First()) is { } option && (option.IsEmptyBar || option.Plates.Count > 0)).GroupBy(group => group.Key.Bar).Any(bar => bar.Count() > 1)
                ? localization["Prepare_Changes"]
                : string.Empty);
    }

    private BarPicture? BarPictureOf(Workout workout, WorkoutStep step) => OptionOf(workout, step) is { } option ? texts.Bar(option) : null;

    /// <param name="workout">The running workout.</param>
    /// <param name="step">The set the weight is for.</param>
    /// <param name="previous">In a break, the set that was just finished. Then the text also says that something has to be changed.</param>
    private string PlateText(Workout workout, WorkoutStep step, int? previous)
    {
        if (OptionOf(workout, step) is not { } option || texts.Plates(option) is not { Length: > 0 } plates)
        {
            return string.Empty;
        }

        var before = previous is { } index ? workout.Steps.Take(index + 1).LastOrDefault(done => done.Kilograms is not null && BarOf(done) == BarOf(step)) : null;
        return before is not null && before.Kilograms != step.Kilograms ? localization.Format("Workout_ChangePlates", plates) : plates;
    }

    /// <summary>
    /// One dumbbell of a pair keeps the plates of the pair, even if fewer plates would make the same weight.
    /// Otherwise they would have to be changed for nothing.
    /// </summary>
    private LoadOption? OptionOf(Workout workout, WorkoutStep step)
    {
        var owner = LoadOf(step) == LoadKind.Single
            ? workout.Steps.FirstOrDefault(other => other.Kilograms == step.Kilograms && LoadOf(other) == LoadKind.Pair, step)
            : step;
        return workout.Loads.TryGetValue(owner.ExerciseId, out var options) ? options.FirstOrDefault(option => option.Kilograms == step.Kilograms) : null;
    }

    private LoadKind LoadOf(WorkoutStep step) => exercises.Get(step.ExerciseId).Load;

    /// <summary>One and two dumbbells use the same handles.</summary>
    private LoadKind BarOf(WorkoutStep step) => LoadOf(step) is LoadKind.Pair ? LoadKind.Single : LoadOf(step);

    /// <summary>Rounds say more than a number of sets: after one set of everything it starts again.</summary>
    private string Position(Workout workout, int index)
    {
        index = Math.Min(index, workout.Steps.Count - 1);
        if (!workout.IsCircuit)
        {
            return localization.Format("Workout_Step", index + 1, workout.Steps.Count);
        }

        // Both sides of an exercise count as one.
        var round = workout.Steps[index].SetNumber;
        bool Counts(WorkoutStep step) => step.SetNumber == round && step.Side != SecondSide;
        return localization.Format(
            "Workout_Round",
            round,
            workout.Steps.Max(step => step.SetCount),
            workout.Steps.Take(index + 1).Count(Counts),
            workout.Steps.Count(Counts));
    }

    private string NextText(WorkoutStep next) => next.Side == SecondSide
        ? localization["Workout_NextSide"]
        : localization.Format("Workout_Next", exercises.NameOf(next.ExerciseId));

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
        WorkoutPhase.Preparing => string.Empty,
        WorkoutPhase.Resting => localization[step.Side == SecondSide ? "Workout_ChangeSide" : "Workout_Rest"],
        WorkoutPhase.Finished => localization["Workout_EffortQuestion"],
        _ when step is { IsMeasuring: true, Kilograms: not null } => localization["Workout_MeasureWeight"],
        _ when step.IsMeasuring => localization.Format(step.Unit == MeasureUnit.Seconds ? "Workout_MeasureSeconds" : "Workout_MeasureReps", RepProgression.ReserveOf(step.Unit)),
        _ when step.IsOpenEnded => localization["DayHint_Test"],
        _ => localization.Format("Workout_Mistake", localization.Pick(exercise.Mistake) ?? string.Empty),
    };
}
