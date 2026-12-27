using AgredoApplication.SportScience.Guidelines;
using AgredoApplication.SportScience.Trends;
using AgredoApplication.SportScience.Volume;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;

namespace UniFit.Services.Statistics;

public sealed record MuscleVolume(Muscle Muscle, double Sets, VolumeBand Band);

public sealed record PersonalBest(string ExerciseId, MeasureUnit Unit, int Amount, DateOnly Day, double? Kilograms = null);

/// <param name="Muscles">Strength sets per muscle in the last seven days. Muscles without a set are included.</param>
/// <param name="LoadPerWeek">Training load per calendar week, oldest first.</param>
/// <param name="Guideline">The last seven days compared with the WHO recommendation.</param>
/// <param name="EnergyKcal">Energy of the last seven days, or null without a body weight.</param>
/// <param name="VolumeKilograms">Weight times repetitions of the last seven days.</param>
/// <param name="Bests">Best single set per exercise, latest first. With weights the heavier set wins.</param>
public sealed record TrainingInsights(
    IReadOnlyList<MuscleVolume> Muscles,
    IReadOnlyList<int> LoadPerWeek,
    GuidelineProgress Guideline,
    double? EnergyKcal,
    double VolumeKilograms,
    IReadOnlyList<PersonalBest> Bests);

/// <summary>Results of one goal over time.</summary>
/// <param name="Bests">
/// Best set per training day, oldest first. For goals with a weight it is the weight that fits the
/// repetitions of the target, so sets with different weights share one line.
/// </param>
/// <param name="Trend">Trend through the maximum tests, or null with too few of them.</param>
public sealed record GoalHistory(IReadOnlyList<double> Bests, PerformanceTrend? Trend);

public interface IStatisticsService
{
    Task<TrainingInsights> GetInsightsAsync(int weeks);

    Task<GoalHistory> GetGoalHistoryAsync(Goal goal);

    /// <summary>Exercises in which a workout beat every earlier one. A first attempt is not a record.</summary>
    IReadOnlyList<PersonalBest> FindNewBests(IReadOnlyList<WorkoutRecord> earlier, WorkoutRecord workout);
}
