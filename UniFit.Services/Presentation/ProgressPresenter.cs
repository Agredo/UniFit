using AgredoApplication.SportScience.Guidelines;
using AgredoApplication.SportScience.Trends;
using AgredoApplication.SportScience.Volume;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Gamification;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Statistics;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class ProgressPresenter(
    ITodayPresenter today,
    IGoalService goals,
    IPlanService plans,
    IWorkoutLogService log,
    IStatisticsService statistics,
    IGamificationService gamification,
    IExerciseService exercises,
    IDisplayTextService texts,
    ILocalizationService localization) : IProgressPresenter
{
    private const int ChartWeeks = 8;
    private const int HistoryLength = 20;
    private const int BestsLength = 8;

    /// <summary>Forecasts beyond two years say nothing any more.</summary>
    private const double LongestForecastWeeks = 104;

    public async Task<ProgressOverview> GetProgressAsync()
    {
        var stats = await log.GetStatsAsync(ChartWeeks);
        var insights = await statistics.GetInsightsAsync(ChartWeeks);
        var status = await gamification.GetStatusAsync();
        var planNames = (await plans.GetPlansAsync()).ToDictionary(plan => plan.Id, plan => localization.Pick(plan.Name) ?? plan.Id);

        return new ProgressOverview(
            stats.CurrentStreak,
            stats.BestStreak,
            stats.TotalWorkouts,
            stats.TotalMinutes,
            LevelOf(status),
            WeekTargetText.Of(status, localization),
            stats.WorkoutsPerWeek,
            insights.LoadPerWeek,
            await GoalsAsync(),
            insights.Muscles.Where(volume => volume.Sets > 0).Select(ToRow).ToList(),
            localization.Format("Progress_Untrained", texts.Muscles(insights.Muscles.Where(volume => volume.Band == VolumeBand.None).Select(volume => volume.Muscle))),
            GuidelineOf(insights.Guideline),
            insights.EnergyKcal is { } energy
                ? localization.Format("Progress_Energy", (Math.Round(energy / 10) * 10).ToString("N0", localization.Culture))
                : localization["Progress_EnergyMissing"],
            insights.VolumeKilograms > 0 ? localization.Format("Progress_Volume", Math.Round(insights.VolumeKilograms).ToString("N0", localization.Culture)) : string.Empty,
            insights.Bests.Take(BestsLength).Select(best => new BestRow(exercises.NameOf(best.ExerciseId), BestText(best), DateText(best.Day))).ToList(),
            (await log.GetAllAsync()).Take(HistoryLength).Select(record => ToRow(record, planNames)).ToList());
    }

    public async Task<IReadOnlyList<BadgeCard>> GetBadgesAsync() =>
        (await gamification.GetStatusAsync()).Achievements.Select(state => new BadgeCard(
            localization[$"Badge_{state.Id}"],
            localization[$"BadgeText_{state.Id}"],
            state.IsComplete
                ? localization["Badge_Complete"]
                : localization.Format("Badge_Progress", state.Value, state.Target, state.Tier, state.Tiers.Count),
            state.IsComplete ? 1 : Math.Clamp(state.Value / (double)state.Target, 0, 1),
            state.Tier > 0)).ToList();

    public RewardText Describe(WorkoutReward reward)
    {
        var lines = new List<string>();
        if (reward.NewLevel is { } level)
        {
            lines.Add(localization.Format("Reward_Level", level));
        }

        if (reward.ReachedWeeklyTarget)
        {
            lines.Add(localization["Reward_Week"]);
        }

        lines.AddRange(reward.Bests.Select(best => localization.Format("Reward_Best", exercises.NameOf(best.ExerciseId), BestText(best))));
        lines.AddRange(reward.Achievements.Select(state => localization.Format("Reward_Badge", localization[$"Badge_{state.Id}"], state.Tier, state.Tiers.Count)));
        if (reward.Points > 0)
        {
            lines.Add(localization.Format("Reward_Points", reward.Points));
        }

        return new RewardText(localization["Reward_Title"], string.Join(Environment.NewLine, lines));
    }

    private LevelCard LevelOf(PlayerStatus status) => new(
        localization.Format("Level_Title", status.Level),
        localization.Format("Level_Points", status.Points),
        (status.Points - status.LevelStart) / (double)(status.NextLevelStart - status.LevelStart),
        localization.Format("Level_Next", status.NextLevelStart - status.Points, status.Level + 1));

    private async Task<IReadOnlyList<GoalProgressCard>> GoalsAsync()
    {
        var cards = (await today.GetGoalCardsAsync()).ToDictionary(card => card.Id);
        var result = new List<GoalProgressCard>();
        foreach (var goal in (await goals.GetTodayAsync()).Select(day => day.Goal))
        {
            var history = await statistics.GetGoalHistoryAsync(goal.Id, goal.ExerciseId);
            result.Add(new GoalProgressCard(
                cards[goal.Id],
                history.Bests.Select(best => (double)best).ToList(),
                goal.Target,
                goal.ReachedDay is null ? TrendText(history.Trend, goal.Target) : string.Empty));
        }

        return result;
    }

    private string TrendText(PerformanceTrend? trend, int target)
    {
        if (trend is null)
        {
            return localization["Trend_TooFew"];
        }

        return trend.WeeksUntil(target) is { } weeks && weeks.Slow <= LongestForecastWeeks
            ? localization.Format("Trend_Weeks", Math.Max(1, (int)Math.Floor(weeks.Fast)), Math.Max(2, (int)Math.Ceiling(weeks.Slow)))
            : localization["Trend_Unclear"];
    }

    private string BestText(PersonalBest best) =>
        texts.AmountWithWeight(best.Amount, best.Unit, best.Kilograms, exercises.Get(best.ExerciseId).Load);

    private MuscleRow ToRow(MuscleVolume volume) => new(
        texts.Muscles([volume.Muscle]),
        localization.Format("Progress_Sets", volume.Sets, localization[$"Band_{volume.Band}"]),
        Math.Clamp(volume.Sets / WeeklyVolume.HighFrom, 0, 1));

    private GuidelineCard GuidelineOf(GuidelineProgress progress) => new(
        localization.Format("Guideline_Endurance", Math.Round(progress.EquivalentMinutes), WhoGuideline.EnduranceMinutes),
        Math.Clamp(progress.EnduranceShare, 0, 1),
        localization.Format("Guideline_Strength", Math.Round(progress.StrengthShare * WhoGuideline.StrengthDays), WhoGuideline.StrengthDays),
        Math.Clamp(progress.StrengthShare, 0, 1));

    private HistoryRow ToRow(WorkoutRecord record, Dictionary<string, string> planNames)
    {
        var names = record.Sets.Select(set => set.ExerciseId).Distinct().Select(exercises.NameOf).ToList();
        var title = record.PlanId is { } planId && planNames.TryGetValue(planId, out var planName)
            ? planName
            : string.Join(", ", names);
        var first = record.Sets.FirstOrDefault();
        var details = names.Count == 1 && first is not null
            ? texts.Amount(record.Sets.Sum(set => set.Done), first.Unit)
            : localization.Format("History_Exercises", names.Count, texts.Clock(record.DurationSeconds));
        return new HistoryRow(record.Id, DateText(DateOnly.FromDayNumber(record.Day)), title, record.IsPartial ? localization.Format("History_Partial", details) : details);
    }

    private string DateText(DateOnly day) => day.ToString("d", localization.Culture);
}
