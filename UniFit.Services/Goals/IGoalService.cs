using UniFit.Models.Goals;

namespace UniFit.Services.Goals;

/// <summary>A goal and how far it is.</summary>
/// <param name="Goal">The goal itself.</param>
/// <param name="Forecast">Estimated time to the target.</param>
/// <param name="Progress">How close the best set is to the target, 0 to 1.</param>
/// <param name="NextKilograms">Next target weight once this one is reached. Null without a weight.</param>
/// <param name="HeaviestKilograms">Heaviest own weight when it is too light for the target, otherwise null.</param>
public sealed record GoalDay(
    Goal Goal,
    GoalForecast Forecast,
    double Progress,
    double? NextKilograms = null,
    double? HeaviestKilograms = null)
{
    /// <summary>The next round number, or null when the target itself comes next.</summary>
    public GoalMilestone? Milestone { get; init; }
}

public sealed record GoalMilestone(int Amount, GoalForecast Forecast);

public interface IGoalService
{
    Task<IReadOnlyList<GoalDay>> GetAllAsync();
    Task<Goal?> FindAsync(Guid goalId);
    Task CreateAsync(GoalDraft draft);

    /// <param name="goalId">The goal to change. Its exercise stays the same.</param>
    /// <param name="draft">The new values.</param>
    /// <param name="hasNewLevel">True when the user corrected what works today. Otherwise the progress is kept.</param>
    Task UpdateAsync(Guid goalId, GoalDraft draft, bool hasNewLevel);

    GoalForecast Preview(GoalDraft draft);

    /// <returns>True when this session reached the goal.</returns>
    Task<bool> ApplyAsync(Guid goalId, SessionOutcome outcome);

    /// <summary>Raises the repetitions, or the weight for goals with one.</summary>
    Task RaiseTargetAsync(Guid goalId);

    int SuggestNextTarget(Goal goal);
    Task DeleteAsync(Guid goalId);
}
