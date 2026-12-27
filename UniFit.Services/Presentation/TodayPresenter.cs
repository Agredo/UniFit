using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Exercises;
using UniFit.Services.Gamification;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class TodayPresenter(
    IGoalService goals,
    IPlanService plans,
    IWorkoutFactory workouts,
    IGamificationService gamification,
    IExerciseService exercises,
    IDisplayTextService texts,
    ILocalizationService localization) : ITodayPresenter
{
    public async Task<TodayOverview> GetTodayAsync()
    {
        return new TodayOverview(await GetGoalCardsAsync(), await ActivePlanAsync(), WeekTargetText.Of(await gamification.GetStatusAsync(), localization));
    }

    public async Task<IReadOnlyList<GoalCard>> GetGoalCardsAsync() =>
        (await goals.GetTodayAsync()).Select(ToCard).ToList();

    private GoalCard ToCard(GoalDay day)
    {
        var goal = day.Goal;
        var exercise = exercises.Get(goal.ExerciseId);
        var isVariation = goal.TrainingExerciseId != goal.ExerciseId;
        var hint = HintOf(day);
        if (isVariation)
        {
            hint = localization.Format("Goal_Variation", exercises.NameOf(goal.TrainingExerciseId)) + " " + hint;
        }

        return new GoalCard(
            goal.Id,
            goal.TrainingExerciseId,
            exercises.NameOf(goal.ExerciseId),
            TargetText(goal, exercise),
            day.Prescription is { } p ? texts.DayTitle(p.Kind) : localization[day.IsRestDay ? "Day_Rest" : "Day_Done"],
            day.Prescription is { } todo ? texts.Prescription(todo, exercises.Get(todo.ExerciseId)) : localization[day.IsRestDay ? "Prescription_Rest" : "Prescription_Done"],
            hint,
            day.Progress,
            localization.Format("Goal_Best", AmountOf(goal.BestSet, goal.BestKilograms, exercise)),
            texts.Forecast(day.Forecast),
            goal.ReachedDay is not null,
            localization.Format("Goal_Raise", day.NextKilograms is { } next ? texts.Weight(next, exercise.Load) : texts.Amount(goals.SuggestNextTarget(goal), exercise)),
            day.Prescription is { } work ? workouts.FromPrescription(goal, work) : null);
    }

    private string TargetText(Goal goal, Exercise exercise) => goal switch
    {
        { TargetKilograms: { } kilograms } => localization.Format("Goal_TargetWeight", AmountOf(goal.Target, kilograms, exercise)),
        { Style: GoalStyle.SingleSet } => localization.Format("Goal_TargetSingle", texts.Amount(goal.Target, exercise)),
        _ => localization.Format("Goal_TargetSpread", texts.Amount(goal.Target, exercise)),
    };

    private string AmountOf(int amount, double kilograms, Exercise exercise) =>
        exercise.Load == LoadKind.None
            ? texts.Amount(amount, exercise)
            : localization.Format("Amount_WithWeight", texts.Amount(amount, exercise), texts.Weight(kilograms, exercise.Load));

    private string HintOf(GoalDay day)
    {
        var hint = day switch
        {
            { IsRestDay: true } => localization["DayHint_Rest"],
            { Prescription: null } => localization["DayHint_Done"],
            { Prescription: { Kind: DayKind.Maintain, Kilograms: not null } } => localization["DayHint_MaintainWeight"],
            _ => texts.DayHint(day.Prescription!.Kind),
        };

        if (day is not { HeaviestKilograms: { } heaviest, Goal.TargetKilograms: { } target })
        {
            return hint;
        }

        var load = exercises.Get(day.Goal.ExerciseId).Load;
        return $"{hint} {localization.Format("Goal_MissingWeight", texts.Weight(heaviest, load), texts.Weight(target, load))}";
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
}
