using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Training;

namespace UniFit.Services.Presentation;

// Ready-to-show data. Every text is already in the current language.

/// <param name="ValueText">In short how far it is, for example "3 of 50".</param>
/// <param name="NextText">The next step and when it comes.</param>
/// <param name="StatusText">What the user should know, for example that the plan does not train it. Can be empty.</param>
/// <param name="CanTake">The running plan leaves it out, but could take it in.</param>
public sealed record GoalCard(
    Guid Id,
    string ExerciseId,
    string Name,
    string TargetText,
    string ValueText,
    string NextText,
    string StatusText,
    double Progress,
    string ProgressText,
    string ForecastText,
    bool IsReached,
    string RaiseText,
    bool CanTake);

/// <param name="Overline">The week, or that today is done.</param>
/// <param name="NoteText">What is special today, for example that something gets measured. Can be empty.</param>
public sealed record ActivePlanCard(
    string PlanId,
    string Name,
    string Overline,
    string NextName,
    string TimeText,
    string NoteText,
    double Progress,
    string ProgressText,
    bool IsCompleted,
    bool IsDoneToday,
    IReadOnlyList<PlanExerciseRow> Exercises,
    Workout Workout)
{
    public bool IsOpen => !IsCompleted && !IsDoneToday;
}

public sealed record TodayOverview(IReadOnlyList<GoalCard> Goals, ActivePlanCard? Plan, WeekTargetCard Week);

public sealed record ExerciseCard(
    string Id,
    string Name,
    string Category,
    string Level,
    string MuscleText,
    IReadOnlyList<Muscle> PrimaryMuscles,
    IReadOnlyList<Muscle> SecondaryMuscles);

public sealed record NumberedText(string Number, string Text);

public sealed record SourceCard(string Id, string Title, string Byline, string Finding, string Url);

public sealed record ExerciseDetail(
    ExerciseCard Card,
    string PrimaryText,
    string SecondaryText,
    int Strength,
    int Cardio,
    int Mobility,
    ExerciseCard? Easier,
    ExerciseCard? Harder,
    string NeedsText,
    bool HasWeight);

public sealed record PlanCard(string Id, string Name, string Summary, string Category, string Facts, string CoverExerciseId, bool IsActive, bool IsOwn, string NeedsText);

/// <param name="NowText">What to do next time.</param>
/// <param name="StartText">What the plan began with, or empty before the first workout.</param>
/// <param name="GoalText">Target and best set of the goal behind it, or empty.</param>
public sealed record PlanExerciseRow(string ExerciseId, string Name, string NowText, string StartText = "", string GoalText = "");

public sealed record PlanWorkoutCard(string Name, string Facts, IReadOnlyList<PlanExerciseRow> Exercises, Workout Workout, bool IsNext);

/// <summary>Where the user stands in the running plan.</summary>
public sealed record PlanStateCard(string WeekText, string WorkoutsText, double Progress, string NextText);

/// <summary>One line of an overview, for example "Per workout" and "about 25 min.".</summary>
public sealed record FactRow(string Name, string Text);

/// <param name="TurnsText">That there is one workout per day, if the plan has more than one. Otherwise empty.</param>
public sealed record PlanDetail(
    PlanCard Card,
    IReadOnlyList<PlanWorkoutCard> Workouts,
    PlanStateCard? State,
    string StartText,
    string TurnsText,
    bool IsMissingEquipment,
    IReadOnlyList<FactRow> Facts,
    IReadOnlyList<Muscle> PrimaryMuscles,
    IReadOnlyList<Muscle> SecondaryMuscles,
    string PrimaryText,
    string SecondaryText,
    IReadOnlyList<MuscleRow> Muscles,
    string UntrainedText,
    int Strength,
    int Cardio,
    int Mobility);

/// <summary>One entry of a filter bar. <see cref="Key"/> is null for "all".</summary>
public sealed record FilterOption(string? Key, string Name);

/// <summary>A weight that can be picked during a workout.</summary>
public sealed record WeightChoice(double Kilograms, string Text);

/// <summary>One weight to put together before the workout.</summary>
/// <param name="Weight">For example "2 × 10 kg".</param>
/// <param name="Exercises">What it is for.</param>
/// <param name="Bar">The bar to put together. Null for fixed weights.</param>
public sealed record PreparedWeight(string Weight, string Exercises, BarPicture? Bar)
{
    public bool HasBar => Bar is not null;
}

/// <param name="Rounds">How the workout goes.</param>
/// <param name="Weights">Everything to put together, in the order it is needed.</param>
/// <param name="Needs">Bench, rack and so on, or an empty text.</param>
/// <param name="Changes">Said when plates have to be changed on the way, otherwise empty.</param>
public sealed record WorkoutPreparation(string Rounds, IReadOnlyList<PreparedWeight> Weights, string Needs, string Changes);

public sealed record WorkoutView(
    string Title,
    string StepText,
    double Progress,
    string ExerciseId,
    string ExerciseName,
    string SetText,
    string BigText,
    string Hint,
    string NextText,
    IReadOnlyList<Muscle> PrimaryMuscles,
    IReadOnlyList<Muscle> SecondaryMuscles,
    int SuggestedAmount,
    bool ShowAmount,
    bool ShowFeel,
    bool ShowStartTimer,
    bool ShowStopTimer,
    bool ShowRest,
    bool ShowPause,
    string PauseText,
    bool IsFinished,
    IReadOnlyList<WeightChoice> Weights,
    double? Kilograms,
    string PlateText,
    BarPicture? Bar = null,
    WorkoutPreparation? Preparation = null)
{
    /// <summary>In a break there is time to change plates, so the drawing always has its place.</summary>
    public bool ShowRestBar => Bar is not null && ShowRest;

    /// <summary>During a set the figure is more important. The page shows the drawing only if there is room for both.</summary>
    public bool ShowSetBar => Bar is not null && !ShowRest;
    public bool ShowWeight => Weights.Count > 0;
    public bool IsPreparing => Preparation is not null;
    public bool IsRunning => !IsFinished && !IsPreparing;
    public bool IsOpen => !IsFinished;
    public bool ShowNumber => !IsPreparing;
    public bool ShowSetDone => ShowAmount && !ShowFeel;
}
