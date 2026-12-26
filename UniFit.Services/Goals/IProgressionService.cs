using UniFit.Models.Goals;

namespace UniFit.Services.Goals;

/// <summary>The training logic behind a goal. Pure calculation, no storage.</summary>
public interface IProgressionService
{
    Goal Create(string exerciseId, int target, int currentMax, GoalPace pace, GoalStyle style, DateOnly today);

    /// <param name="goal">The goal to plan for.</param>
    /// <param name="today">The current day.</param>
    /// <param name="doneToday">Repetitions or seconds already logged today for the trained exercise.</param>
    /// <returns>Today's work, or null when nothing is left to do.</returns>
    Prescription? Prescribe(Goal goal, DateOnly today, int doneToday);

    void Apply(Goal goal, SessionOutcome outcome);

    /// <summary>Marks the goal as reached, for example once a split daily total is complete.</summary>
    void MarkReached(Goal goal, DateOnly day);

    GoalForecast Forecast(Goal goal);

    /// <summary>Next sensible target once the current one is reached.</summary>
    int SuggestNextTarget(Goal goal);

    void RaiseTarget(Goal goal, int target);
}
