using UniFit.Models.Goals;

namespace UniFit.Services.Goals;

/// <summary>A goal together with what is left for today.</summary>
/// <param name="Goal">The goal itself.</param>
/// <param name="Prescription">Today's work, or null when nothing is left.</param>
/// <param name="Forecast">Estimated time to the target.</param>
/// <param name="Progress">How close the best set is to the target, 0 to 1.</param>
/// <param name="IsRestDay">True when nothing is planned because the muscles recover.</param>
/// <param name="NextKilograms">Next target weight once this one is reached. Null without a weight.</param>
/// <param name="HeaviestKilograms">Heaviest own weight when it is too light for the target, otherwise null.</param>
public sealed record GoalDay(
    Goal Goal,
    Prescription? Prescription,
    GoalForecast Forecast,
    double Progress,
    bool IsRestDay = false,
    double? NextKilograms = null,
    double? HeaviestKilograms = null);

public interface IGoalService
{
    Task<IReadOnlyList<GoalDay>> GetTodayAsync();
    Task CreateAsync(GoalDraft draft);
    GoalForecast Preview(GoalDraft draft);

    /// <returns>True when this session reached the goal.</returns>
    Task<bool> ApplyAsync(Guid goalId, SessionOutcome outcome);

    /// <summary>Raises the repetitions, or the weight for goals with one.</summary>
    Task RaiseTargetAsync(Guid goalId);

    int SuggestNextTarget(Goal goal);
    Task DeleteAsync(Guid goalId);
}
