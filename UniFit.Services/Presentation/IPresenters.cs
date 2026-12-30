using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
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

    /// <param name="text">Part of the name.</param>
    /// <param name="filterKey">One of <see cref="ExerciseFilters"/>.</param>
    /// <param name="muscles">Only exercises for one of them, the best first. Empty means all exercises.</param>
    IReadOnlyList<ExerciseCard> Exercises(string? text, string? filterKey, IReadOnlyList<Muscle> muscles);

    /// <param name="hasMissing">Also offers what the plan leaves out.</param>
    IReadOnlyList<FilterOption> RegionFilters(bool hasMissing);

    /// <param name="regionKey">One of <see cref="RegionFilters"/>.</param>
    /// <param name="missing">What the plan leaves out.</param>
    IReadOnlyList<Muscle> MusclesOf(string? regionKey, IReadOnlyList<Muscle> missing);

    /// <summary>What the list is limited to, and how many exercises are left. Empty without muscles.</summary>
    string MuscleFilterText(string? regionName, IReadOnlyList<Muscle> muscles, int count);

    /// <returns>Muscles that the running plan leaves out, or nothing without a plan.</returns>
    Task<IReadOnlyList<Muscle>> MissingInPlanAsync();

    IReadOnlyList<ExerciseCard> GoalCandidates();
    ExerciseDetail Exercise(string id);

    /// <summary>True when something the exercise needs was not entered as equipment.</summary>
    Task<bool> IsMissingEquipmentAsync(string exerciseId);

    IReadOnlyList<FilterOption> PlanFilters();
    Task<IReadOnlyList<PlanCard>> PlansAsync(string? filterKey);
    Task<PlanDetail?> PlanAsync(string id);

    /// <summary>The same for a plan that is not saved yet.</summary>
    Task<PlanDetail> DescribeAsync(TrainingPlan plan);

    /// <summary>Says that the workouts of a plan take turns. Empty with only one.</summary>
    string TurnsText(IReadOnlyList<string> workouts);

    IReadOnlyList<SourceCard> Sources();
    SourceCard Source(string id);
}

public interface IWorkoutPresenter
{
    WorkoutView Describe(IWorkoutRunner runner);
}
