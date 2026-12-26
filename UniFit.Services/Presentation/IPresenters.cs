using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public interface ITodayPresenter
{
    Task<TodayOverview> GetTodayAsync();
    Task<ProgressOverview> GetProgressAsync();
}

public interface ICatalogPresenter
{
    IReadOnlyList<FilterOption> ExerciseFilters();
    IReadOnlyList<ExerciseCard> Exercises(string? text, string? filterKey);
    IReadOnlyList<ExerciseCard> GoalCandidates();
    ExerciseDetail Exercise(string id);
    MeasureUnit UnitOf(string exerciseId);

    IReadOnlyList<FilterOption> PlanFilters();
    Task<IReadOnlyList<PlanCard>> PlansAsync(string? filterKey);
    Task<PlanDetail?> PlanAsync(string id);

    IReadOnlyList<SourceCard> Sources();
}

public interface IWorkoutPresenter
{
    WorkoutView Describe(IWorkoutRunner runner);
}
