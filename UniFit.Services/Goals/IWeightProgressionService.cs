using UniFit.Models.Goals;
using UniFit.Services.Equipment;

namespace UniFit.Services.Goals;

/// <summary>The training logic behind a goal with a weight. Pure calculation, no storage.</summary>
public interface IWeightProgressionService
{
    Goal Create(GoalDraft draft, DateOnly today);

    /// <param name="goal">The goal to plan for.</param>
    /// <param name="today">The current day.</param>
    /// <param name="last">Latest session of the exercise since the goal exists.</param>
    /// <param name="available">Weights that are there, from light to heavy. May be empty.</param>
    /// <returns>Today's work, or null when it is done or a rest day.</returns>
    Prescription? Prescribe(Goal goal, DateOnly today, LastLoad? last, IReadOnlyList<double> available);

    void Apply(Goal goal, SessionOutcome outcome);

    GoalForecast Forecast(Goal goal);

    /// <summary>How close the best set is to the target, 0 to 1.</summary>
    double ProgressOf(Goal goal);

    void RaiseTarget(Goal goal, double kilograms);
}
