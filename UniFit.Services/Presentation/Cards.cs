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

public sealed record TodayOverview(IReadOnlyList<GoalCard> Goals, ActivePlanCard? Plan, string StreakText);

public sealed record ExerciseCard(
    string Id,
    string Name,
    string Category,
    string Level,
    string MuscleText,
    IReadOnlyList<Muscle> PrimaryMuscles,
    IReadOnlyList<Muscle> SecondaryMuscles);

public sealed record NumberedText(string Number, string Text);

public sealed record SourceCard(string Title, string Byline, string Finding, string Url);

public sealed record ExerciseDetail(
    ExerciseCard Card,
    string Summary,
    IReadOnlyList<NumberedText> Steps,
    string Mistake,
    string PrimaryText,
    string SecondaryText,
    int Strength,
    int Cardio,
    int Mobility,
    ExerciseCard? Easier,
    ExerciseCard? Harder,
    IReadOnlyList<SourceCard> Sources);

public sealed record PlanCard(string Id, string Name, string Summary, string Category, string Facts, string CoverExerciseId, bool IsActive, bool IsOwn);

public sealed record PlanExerciseRow(string ExerciseId, string Name, string AmountText);

public sealed record PlanWorkoutCard(string Name, string Facts, IReadOnlyList<PlanExerciseRow> Exercises, Workout Workout);

public sealed record PlanDetail(PlanCard Card, IReadOnlyList<PlanWorkoutCard> Workouts);

/// <summary>One entry of a filter bar. <see cref="Key"/> is null for "all".</summary>
public sealed record FilterOption(string? Key, string Name);

public sealed record HistoryRow(string Date, string Title, string Details);

public sealed record ProgressOverview(
    int CurrentStreak,
    int BestStreak,
    int TotalWorkouts,
    int TotalMinutes,
    IReadOnlyList<int> WorkoutsPerWeek,
    IReadOnlyList<GoalCard> Goals,
    IReadOnlyList<HistoryRow> History);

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
    bool IsFinished)
{
    public bool IsRunning => !IsFinished;
}
