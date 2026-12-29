using UniFit.Models.Exercises;
using UniFit.Models.Training;

namespace UniFit.Services.Presentation;

// Ready-to-show data. Every text is already in the current language.

public sealed record GoalCard(
    Guid Id,
    string ExerciseId,
    string Name,
    string TargetText,
    string DayTitle,
    string Prescription,
    string Hint,
    double Progress,
    string ProgressText,
    string ForecastText,
    bool IsReached,
    string RaiseText,
    Workout? Workout)
{
    public bool CanStart => Workout is not null;
}

public sealed record ActivePlanCard(string PlanId, string Name, string WeekText, string NextName, string NextText, double Progress, bool IsCompleted, Workout Workout);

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

public sealed record PlanExerciseRow(string ExerciseId, string Name, string AmountText);

public sealed record PlanWorkoutCard(string Name, string Facts, IReadOnlyList<PlanExerciseRow> Exercises, Workout Workout);

/// <summary>One line of an overview, for example "Per workout" and "about 25 min.".</summary>
public sealed record FactRow(string Name, string Text);

public sealed record PlanDetail(
    PlanCard Card,
    IReadOnlyList<PlanWorkoutCard> Workouts,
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
    bool ShowStartTimer,
    bool ShowStopTimer,
    bool ShowRest,
    bool ShowPause,
    string PauseText,
    bool IsFinished,
    IReadOnlyList<WeightChoice> Weights,
    double? Kilograms,
    string PlateText)
{
    public bool ShowWeight => Weights.Count > 0;
    public bool IsRunning => !IsFinished;
}
