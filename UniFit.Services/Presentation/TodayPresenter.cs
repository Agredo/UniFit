using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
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
    IWorkoutPlanner planner,
    IWorkoutTimeEstimator estimator,
    IGamificationService gamification,
    IExerciseService exercises,
    IDisplayTextService texts,
    ILocalizationService localization) : ITodayPresenter
{
    private readonly PlanRows rows = new(planner, exercises, texts, localization);

    public async Task<TodayOverview> GetTodayAsync()
    {
        var cards = await GetGoalCardsAsync();
        return new TodayOverview(cards, await ActivePlanAsync(), WeekTargetText.Of(await gamification.GetStatusAsync(), localization));
    }

    public async Task<IReadOnlyList<GoalCard>> GetGoalCardsAsync()
    {
        var plan = await plans.GetActiveAsync() is { IsCompleted: false } active ? active.Plan : null;
        return (await goals.GetAllAsync()).Select(day => ToCard(day, plan)).ToList();
    }

    private GoalCard ToCard(GoalDay day, TrainingPlan? plan)
    {
        var goal = day.Goal;
        var exercise = exercises.Get(goal.ExerciseId);
        var isReached = goal.ReachedDay is not null;
        var isPaused = plan is not null && !isReached && !goal.IsIn(plan);

        // Somebody who wants fixed numbers gets them, so only other plans can take the goal in.
        var canTake = isPaused && (plan!.IsAdaptive() || !plans.IsUserPlan(plan.Id));
        return new GoalCard(
            goal.Id,
            goal.ExerciseId,
            exercises.NameOf(goal.ExerciseId),
            TargetText(goal, exercise),
            ValueText(goal, exercise),
            isReached
                ? localization["Forecast_Reached"]
                : day.Milestone is { Forecast.IsUnknown: false } milestone
                    ? localization.Format("Goal_Milestone", texts.Amount(milestone.Amount, exercise), texts.Forecast(milestone.Forecast))
                    : texts.Forecast(day.Forecast),
            isPaused ? localization[canTake ? "Goal_NotInPlan" : "Goal_Paused"] : StatusOf(day, exercise),
            day.Progress,
            goal.BestSet > 0 ? localization.Format("Goal_Best", AmountOf(goal.BestSet, goal.BestKilograms, exercise)) : localization["Goal_NoBest"],
            texts.Forecast(day.Forecast),
            isReached,
            localization.Format("Goal_Raise", day.NextKilograms is { } next ? texts.Weight(next, exercise.Load) : texts.Amount(goals.SuggestNextTarget(goal), exercise)),
            canTake);
    }

    private string TargetText(Goal goal, Exercise exercise) => goal switch
    {
        { TargetKilograms: { } kilograms } => localization.Format("Goal_TargetWeight", AmountOf(goal.Target, kilograms, exercise)),
        { Style: GoalStyle.SingleSet } => localization.Format("Goal_TargetSingle", texts.Amount(goal.Target, exercise)),
        _ => localization.Format("Goal_TargetSpread", texts.Amount(goal.Target, exercise)),
    };

    private string ValueText(Goal goal, Exercise exercise) => goal.TargetKilograms is { } kilograms
        ? localization.Format("Goal_Value", goal.BestKilograms > 0 ? texts.Weight(goal.BestKilograms, exercise.Load) : "0", texts.Weight(kilograms, exercise.Load))
        : localization.Format("Goal_Value", goal.BestSet, texts.Amount(goal.Target, exercise.Measure));

    private string AmountOf(int amount, double kilograms, Exercise exercise) =>
        exercise.Load == LoadKind.None
            ? texts.Amount(amount, exercise)
            : localization.Format("Amount_WithWeight", texts.Amount(amount, exercise), texts.Weight(kilograms, exercise.Load));

    private string StatusOf(GoalDay day, Exercise exercise)
    {
        if (day is { HeaviestKilograms: { } heaviest, Goal.TargetKilograms: { } target })
        {
            return localization.Format("Goal_MissingWeight", texts.Weight(heaviest, exercise.Load), texts.Weight(target, exercise.Load));
        }

        return day.Goal.TrainingExerciseId != day.Goal.ExerciseId ? localization.Format("Goal_Variation", exercises.NameOf(day.Goal.TrainingExerciseId)) : string.Empty;
    }

    private async Task<ActivePlanCard?> ActivePlanAsync()
    {
        if (await plans.GetActiveAsync() is not { } day)
        {
            return null;
        }

        // After today's workout the card already shows the next one, with recovered muscles.
        var now = await planner.LoadAsync();
        var state = day.DoneToday ? now.Rested() : now;
        var workout = planner.Build(day.Plan, day.Next, state);
        return new ActivePlanCard(
            day.Plan.Id,
            localization.Pick(day.Plan.Name) ?? day.Plan.Id,
            day.IsCompleted ? localization["Plan_Completed"] : day.DoneToday ? localization["Plan_DoneToday"] : localization.Format("Plan_Week", day.Week, day.Plan.Weeks),
            day.DoneToday ? localization.Format("Plan_NextWorkout", workout.Title) : workout.Title,
            localization.Format("Plan_Minutes", estimator.MinutesOf(workout, state.Records)),
            day.DoneToday ? string.Empty : NoteOf(workout),
            Math.Clamp(day.State.CompletedWorkouts / (double)day.Total, 0, 1),
            localization.Format("Plan_WorkoutsDone", Math.Min(day.State.CompletedWorkouts, day.Total), day.Total),
            day.IsCompleted,
            day.DoneToday,
            rows.Of(day.Plan, day.Next, state, null),
            planner.Build(day.Plan, day.Next, now));
    }

    private string NoteOf(Workout workout) =>
        workout.Steps.Any(step => step.IsMeasuring) ? localization["Plan_MeasuresToday"]
        : workout.Steps.Any(step => step.Kind == DayKind.Test) ? localization["Plan_TestsToday"]
        : workout.Steps.Any(step => step.Kind == DayKind.Light) ? localization["Plan_LightToday"]
        : string.Empty;
}
