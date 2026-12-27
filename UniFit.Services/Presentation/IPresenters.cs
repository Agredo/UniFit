using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Gamification;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public interface ITodayPresenter
{
    Task<TodayOverview> GetTodayAsync();
    Task<IReadOnlyList<GoalCard>> GetGoalCardsAsync();
}

public interface IProgressPresenter
{
    Task<ProgressOverview> GetProgressAsync();
    Task<IReadOnlyList<BadgeCard>> GetBadgesAsync();
    RewardText Describe(WorkoutReward reward);
}

public interface IProfilePresenter
{
    IReadOnlyList<FilterOption> SexOptions();
    IReadOnlyList<FilterOption> ActivityOptions();
    Task<ProfileOverview> GetAsync();

    /// <returns>What has to be corrected, or null when everything was saved.</returns>
    Task<string?> SaveAsync(ProfileInput input);
}

public interface ICatalogPresenter
{
    IReadOnlyList<FilterOption> ExerciseFilters();
    IReadOnlyList<ExerciseCard> Exercises(string? text, string? filterKey);
    IReadOnlyList<ExerciseCard> GoalCandidates();
    ExerciseDetail Exercise(string id);
    MeasureUnit UnitOf(string exerciseId);

    /// <summary>True when something the exercise needs was not entered as equipment.</summary>
    Task<bool> IsMissingEquipmentAsync(string exerciseId);

    IReadOnlyList<FilterOption> PlanFilters();
    Task<IReadOnlyList<PlanCard>> PlansAsync(string? filterKey);
    Task<PlanDetail?> PlanAsync(string id);

    IReadOnlyList<SourceCard> Sources();
    SourceCard Source(string id);
}

public interface IWorkoutPresenter
{
    WorkoutView Describe(IWorkoutRunner runner);
}
