using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Statistics;

namespace UniFit.Services.Plans;

/// <summary>What a plan means before it has been done. Times are estimates, a week is an average one.</summary>
/// <param name="ShortestSeconds">The shortest workout of the first week.</param>
/// <param name="LongestSeconds">The longest workout of the first week.</param>
/// <param name="FirstWeekSeconds">Average of one workout in the first week.</param>
/// <param name="LastWeekSeconds">Average of one workout in the last week, after all increases.</param>
/// <param name="TotalSeconds">All workouts of the plan together.</param>
/// <param name="DaysLeft">Until the last workout, if the days per week are kept. 0 when the plan is done.</param>
/// <param name="Primary">Muscles that at least one exercise mainly trains, the most trained first.</param>
/// <param name="Secondary">Muscles that only help.</param>
/// <param name="Muscles">Sets per week of strength exercises, counted like in the progress. Only trained muscles, the most trained first.</param>
/// <param name="EnduranceMinutes">Per week, vigorous minutes count twice as in the WHO guideline.</param>
/// <param name="EnergyKcal">Of one workout, or null without a body weight.</param>
public sealed record PlanAnalysis(
    int Workouts,
    double ShortestSeconds,
    double LongestSeconds,
    double FirstWeekSeconds,
    double LastWeekSeconds,
    double TotalSeconds,
    int DaysLeft,
    int Exercises,
    double SetsPerWeek,
    IReadOnlyList<Muscle> Primary,
    IReadOnlyList<Muscle> Secondary,
    IReadOnlyList<MuscleVolume> Muscles,
    EffectRating Rating,
    double StrengthDays,
    double EnduranceMinutes,
    double? EnergyKcal);

public interface IPlanAnalyzer
{
    /// <param name="plan">Needs at least one workout with an exercise.</param>
    /// <param name="completedWorkouts">How many the user has done, if it is the active plan.</param>
    Task<PlanAnalysis> AnalyzeAsync(TrainingPlan plan, int completedWorkouts = 0);
}
