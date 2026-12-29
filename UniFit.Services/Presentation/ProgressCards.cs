using AgredoApplication.SportScience.Volume;
using UniFit.Services.Localization;
using UniFit.Services.Statistics;

namespace UniFit.Services.Presentation;

public sealed record LevelCard(string Title, string PointsText, double Progress, string NextText);

public sealed record WeekTargetCard(string Text, double Progress, string StreakText);

/// <param name="Values">Best set per training day, oldest first. With weights in kilograms.</param>
public sealed record GoalProgressCard(GoalCard Card, IReadOnlyList<double> Values, double Target, string TrendText)
{
    public bool HasChart => Values.Count > 1;
}

public sealed record MuscleRow(string Name, string SetsText, double Progress)
{
    internal static MuscleRow Of(MuscleVolume volume, IDisplayTextService texts, ILocalizationService localization) => new(
        texts.Muscles([volume.Muscle]),
        localization.Format("Progress_Sets", volume.Sets.ToString("0.#", localization.Culture), localization[$"Band_{volume.Band}"]),
        Math.Clamp(volume.Sets / WeeklyVolume.HighFrom, 0, 1));
}

public sealed record GuidelineCard(string EnduranceText, double EnduranceShare, string StrengthText, double StrengthShare);

public sealed record BestRow(string Name, string AmountText, string Date);

public sealed record HistoryRow(Guid Id, string Date, string Title, string Details);

public sealed record ProgressOverview(
    int CurrentStreak,
    int BestStreak,
    int TotalWorkouts,
    int TotalMinutes,
    LevelCard Level,
    WeekTargetCard Week,
    IReadOnlyList<int> WorkoutsPerWeek,
    IReadOnlyList<int> LoadPerWeek,
    IReadOnlyList<GoalProgressCard> Goals,
    IReadOnlyList<MuscleRow> Muscles,
    string UntrainedText,
    GuidelineCard Guideline,
    string EnergyText,
    string VolumeText,
    IReadOnlyList<BestRow> Bests,
    IReadOnlyList<HistoryRow> History)
{
    public bool HasWorkouts => TotalWorkouts > 0;
    public bool HasLoad => LoadPerWeek.Any(load => load > 0);
    public bool HasGoals => Goals.Count > 0;
    public bool HasMuscles => Muscles.Count > 0;
}

public sealed record BadgeCard(string Name, string Description, string ProgressText, double Progress, bool IsEarned);

public sealed record RewardText(string Title, string Message);

public sealed record MetricCard(string Name, string Value, string Note);

/// <summary>The profile as it is typed in. Empty means not given.</summary>
public sealed record ProfileInput(
    string BirthYear,
    string? SexKey,
    string Height,
    string Weight,
    string RestingHeartRate,
    string MaximumHeartRate,
    string? ActivityKey,
    string OtherMinutes,
    int WeeklyTarget);

public sealed record ProfileOverview(ProfileInput Input, IReadOnlyList<MetricCard> Metrics, IReadOnlyList<double> Weights)
{
    public bool HasWeights => Weights.Count > 1;
}
