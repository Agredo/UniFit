using UniFit.Models.Goals;

namespace UniFit.Services.Goals;

/// <summary>A goal together with what is left for today.</summary>
public sealed record GoalDay(Goal Goal, Prescription? Prescription, int DoneToday, GoalForecast Forecast);

public interface IGoalService
{
    Task<IReadOnlyList<GoalDay>> GetTodayAsync();
    Task CreateAsync(string exerciseId, int target, int currentMax, GoalPace pace, GoalStyle style);
    GoalForecast Preview(string exerciseId, int target, int currentMax, GoalPace pace, GoalStyle style);
    /// <returns>True when this session reached the goal.</returns>
    Task<bool> ApplyAsync(Guid goalId, SessionOutcome outcome);
    Task RaiseTargetAsync(Guid goalId);
    int SuggestNextTarget(Goal goal);
    Task DeleteAsync(Guid goalId);
}
