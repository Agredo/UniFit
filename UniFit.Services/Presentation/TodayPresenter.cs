using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class TodayPresenter(
    IGoalService goals,
    IPlanService plans,
    IWorkoutFactory workouts,
    IWorkoutLogService log,
    IExerciseService exercises,
    IDisplayTextService texts,
    ILocalizationService localization) : ITodayPresenter
{
    private const int ChartWeeks = 8;
    private const int HistoryLength = 20;

    public async Task<TodayOverview> GetTodayAsync()
    {
        var stats = await log.GetStatsAsync(1);
        return new TodayOverview(
            await GoalCardsAsync(),
            await ActivePlanAsync(),
            stats.CurrentStreak switch
            {
                0 => localization["Streak_None"],
                1 => localization["Streak_One"],
                _ => localization.Format("Streak_Many", stats.CurrentStreak),
            });
    }

    public async Task<ProgressOverview> GetProgressAsync()
    {
        var stats = await log.GetStatsAsync(ChartWeeks);
        var history = new List<HistoryRow>();
        var planNames = (await plans.GetPlansAsync()).ToDictionary(plan => plan.Id, plan => localization.Pick(plan.Name) ?? plan.Id);
        history.AddRange((await log.GetAllAsync()).Take(HistoryLength).Select(record => ToHistoryRow(record, planNames)));
        return new ProgressOverview(
            stats.CurrentStreak,
            stats.BestStreak,
            stats.TotalWorkouts,
            stats.TotalMinutes,
            stats.WorkoutsPerWeek,
            await GoalCardsAsync(),
            history);
    }

    private async Task<IReadOnlyList<GoalCard>> GoalCardsAsync() =>
        (await goals.GetTodayAsync()).Select(ToCard).ToList();

    private GoalCard ToCard(GoalDay day)
    {
        var goal = day.Goal;
        var unit = exercises.Get(goal.ExerciseId).Measure;
        var isVariation = goal.TrainingExerciseId != goal.ExerciseId;
        var hint = day.Prescription is { } prescription ? texts.DayHint(prescription.Kind) : localization["DayHint_Done"];
        if (isVariation)
        {
            hint = localization.Format("Goal_Variation", exercises.NameOf(goal.TrainingExerciseId)) + " " + hint;
        }

        return new GoalCard(
            goal.Id,
            goal.TrainingExerciseId,
            exercises.NameOf(goal.ExerciseId),
            localization.Format(goal.Style == GoalStyle.SingleSet ? "Goal_TargetSingle" : "Goal_TargetSpread", texts.Amount(goal.Target, unit)),
            day.Prescription is { } p ? texts.DayTitle(p.Kind) : localization["Day_Done"],
            day.Prescription is { } todo ? texts.Prescription(todo) : localization["Prescription_Done"],
            hint,
            goal.ReachedDay is not null ? 1 : Math.Clamp(goal.BestSet / (double)goal.Target, 0, 1),
            localization.Format("Goal_Best", texts.Amount(goal.BestSet, unit)),
            texts.Forecast(day.Forecast),
            goal.ReachedDay is not null,
            localization.Format("Goal_Raise", texts.Amount(goals.SuggestNextTarget(goal), unit)),
            day.Prescription is { } work ? workouts.FromPrescription(goal, work) : null);
    }

    private async Task<ActivePlanCard?> ActivePlanAsync()
    {
        if (await plans.GetActiveAsync() is not { } day)
        {
            return null;
        }

        var total = day.Plan.Weeks * day.Plan.DaysPerWeek;
        return new ActivePlanCard(
            day.Plan.Id,
            localization.Pick(day.Plan.Name) ?? day.Plan.Id,
            day.IsCompleted ? localization["Plan_Completed"] : localization.Format("Plan_Week", day.Week, day.Plan.Weeks),
            day.Next.Title,
            day.DoneToday ? localization["Plan_DoneToday"] : localization.Format("Plan_Minutes", plans.EstimateMinutes(day.Next)),
            Math.Clamp(day.State.CompletedWorkouts / (double)total, 0, 1),
            day.IsCompleted,
            day.Next);
    }

    private HistoryRow ToHistoryRow(WorkoutRecord record, Dictionary<string, string> planNames)
    {
        var names = record.Sets.Select(set => set.ExerciseId).Distinct().Select(exercises.NameOf).ToList();
        var title = record.PlanId is { } planId && planNames.TryGetValue(planId, out var planName)
            ? planName
            : string.Join(", ", names);
        var first = record.Sets.FirstOrDefault();
        var details = names.Count == 1 && first is not null
            ? texts.Amount(record.Sets.Sum(set => set.Done), first.Unit)
            : localization.Format("History_Exercises", names.Count, texts.Clock(record.DurationSeconds));
        return new HistoryRow(DateOnly.FromDayNumber(record.Day).ToString("d", localization.Culture), title, details);
    }
}
