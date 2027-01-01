using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

/// <summary>Where the numbers of a plan come from: a measuring set, the user's own words, earlier workouts and goals.</summary>
public class PlannerTests
{
    private readonly TestApp app = new();

    [Fact]
    public async Task The_first_set_shows_where_to_begin()
    {
        var plan = TestApp.Plan(TestApp.Item("pushup", 50));
        Assert.True(Assert.Single(await app.TargetsAsync(plan)).IsMeasured);

        await app.StartAsync(plan);
        Assert.Equal((true, true), (app.Runner.Step!.IsMeasuring, app.Runner.Step.IsOpenEnded));
        app.Runner.CompleteSet(12);
        Assert.All(app.Runner.Workout!.Steps.Skip(1), step => Assert.Equal((9, false), (step.Amount, step.IsOpenEnded)));

        // From then on every workout follows from the one before.
        await app.FinishAsync(Effort.Right);
        app.Pass(days: 2);
        Assert.Equal((TargetSource.History, 10), await Next(plan));
        await Train(plan, Effort.Easy);
        Assert.Equal((TargetSource.History, 12), await Next(plan));
        await Train(plan, Effort.Hard);
        Assert.Equal((TargetSource.History, 12), await Next(plan));
        await Train(plan, Effort.Hard, step => (6, null));
        Assert.Equal((TargetSource.History, 6), await Next(plan));

        // After a long break nobody knows any more.
        app.Pass(days: 60);
        Assert.Equal(TargetSource.Measured, (await Next(plan)).Source);
    }

    [Fact]
    public async Task The_weaker_side_decides()
    {
        var plan = TestApp.Plan(TestApp.Item("donkey-kick", 15));
        await app.StartAsync(plan);
        app.Runner.CompleteSet(20);
        app.Runner.SkipRest();
        Assert.Equal((true, true), (app.Runner.Step!.IsMeasuring, app.Runner.Step.IsOpenEnded));
        app.Runner.CompleteSet(12);
        Assert.All(app.Runner.Workout!.Steps.Skip(2), step => Assert.Equal(9, step.Amount));
    }

    [Fact]
    public async Task Whoever_knows_the_maximum_does_not_have_to_measure_it()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 4, 6, 8, 10);
        var plan = TestApp.Plan(
            new PlanItem { ExerciseId = "pushup", Amount = 10, KnownMax = 20, KnownDay = app.DayNumber },
            new PlanItem { ExerciseId = "biceps-curl", Amount = 8, KnownMax = 12, KnownKilograms = 8, KnownDay = app.DayNumber });
        var targets = await app.TargetsAsync(plan);
        Assert.All(targets, target => Assert.Equal(TargetSource.Known, target.Source));
        Assert.Equal(13, targets[0].Amount);
        Assert.Equal((8, 8d), (targets[1].Amount, targets[1].Kilograms!.Value));

        // What happened afterwards counts more than what was entered before.
        await Train(plan, Effort.Right);
        Assert.All(await app.TargetsAsync(plan), target => Assert.Equal(TargetSource.History, target.Source));
    }

    [Fact]
    public async Task The_right_weight_is_found_during_the_first_workout()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 4, 6, 8, 10);
        var plan = TestApp.Plan(TestApp.Item("biceps-curl", 8));
        await app.StartAsync(plan);
        Assert.Equal((true, 4d), (app.Runner.Step!.IsMeasuring, app.Runner.Step.Kilograms!.Value));

        app.Runner.CompleteSet(8, Effort.Easy);
        app.Runner.SkipRest();
        Assert.Equal((true, 6d), (app.Runner.Step!.IsMeasuring, app.Runner.Step.Kilograms!.Value));
        app.Runner.CompleteSet(8, Effort.Right);
        app.Runner.SkipRest();
        Assert.Equal((false, 6d), (app.Runner.Step!.IsMeasuring, app.Runner.Step.Kilograms!.Value));
        await app.FinishAsync(Effort.Right);

        var next = Assert.Single(await app.TargetsAsync(plan));
        Assert.Equal((TargetSource.History, 9, 6d), (next.Source, next.Amount, next.Kilograms!.Value));
    }

    [Fact]
    public async Task Whoever_only_knows_the_weight_begins_with_it()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 4, 6, 8, 10);
        var plan = TestApp.Plan(new PlanItem { ExerciseId = "biceps-curl", Amount = 8, KnownKilograms = 8, KnownDay = app.DayNumber });
        var first = Assert.Single(await app.TargetsAsync(plan));
        Assert.Equal((true, true, 8d), (first.IsMeasured, first.IsOwnWeight, first.Kilograms!.Value));

        // How it felt decides about the next set, as always.
        await app.StartAsync(plan);
        Assert.Equal((true, 8d), (app.Runner.Step!.IsMeasuring, app.Runner.Step.Kilograms!.Value));
        app.Runner.CompleteSet(8, Effort.Easy);
        Assert.Equal(10, app.Runner.Workout!.Steps[1].Kilograms);
        app.Runner.CompleteSet(8, Effort.Right);
        await app.FinishAsync(Effort.Right);

        // From then on the workouts count.
        app.Pass(days: 2);
        Assert.Equal(TargetSource.History, Assert.Single(await app.TargetsAsync(plan)).Source);

        // Until the user chooses a weight again. One that is no longer there becomes the next lighter one.
        plan.Workouts[0].Items[0].KnownKilograms = 5;
        plan.Workouts[0].Items[0].KnownDay = app.DayNumber;
        var again = Assert.Single(await app.TargetsAsync(plan));
        Assert.Equal((true, 4d), (again.IsOwnWeight, again.Kilograms!.Value));
    }

    [Fact]
    public async Task A_weight_that_is_too_heavy_goes_down_again()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 4, 6, 8);
        await app.StartAsync(TestApp.Plan(TestApp.Item("biceps-curl", 8)));
        app.Runner.SetWeight(8);
        app.Runner.CompleteSet(5, Effort.Hard);
        Assert.All(app.Runner.Workout!.Steps.Skip(1), step => Assert.Equal((6d, false), (step.Kilograms!.Value, step.IsMeasuring)));
    }

    [Fact]
    public async Task A_plan_with_fixed_numbers_is_left_alone()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 4, 6, 8);
        await app.Goals.CreateAsync(new GoalDraft("pushup", 50, 20));
        var plan = TestApp.Plan(TestApp.Item("pushup", 7), TestApp.Item("squat", 20), new PlanItem { ExerciseId = "biceps-curl", Amount = 9, KnownKilograms = 6 });
        plan.WeeklyIncreasePercent = 0;

        for (var workout = 0; workout < 3; workout++)
        {
            var targets = await app.TargetsAsync(plan);
            Assert.All(targets, target => Assert.Equal((TargetSource.Fixed, 3), (target.Source, target.Sets)));
            Assert.Equal([7, 20, 9], targets.Select(target => target.Amount));
            Assert.Equal(6, targets[2].Kilograms);
            await Train(plan, Effort.Easy);
        }

        Assert.Equal(20, Assert.Single(await app.Goals.GetAllAsync()).Goal.BestSet);
    }

    [Fact]
    public async Task Goals_set_the_numbers_of_their_exercises()
    {
        await app.Goals.CreateAsync(new GoalDraft("pushup", 50, 20));
        await app.Goals.CreateAsync(new GoalDraft("situp", 60, 0) { IsUnknown = true });
        var plan = TestApp.Plan(TestApp.Item("pushup"), TestApp.Item("situp"), TestApp.Item("squat"));

        var targets = await app.TargetsAsync(plan);
        Assert.Equal([TargetSource.Goal, TargetSource.Measured, TargetSource.Measured], targets.Select(target => target.Source));
        Assert.Equal((DayKind.Build, 12), (targets[0].Kind, targets[0].Amount));

        // One workout moves both goals. The measuring set stopped two repetitions before the maximum.
        await Train(plan, Effort.Right, step => (step.IsOpenEnded ? 15 : step.Amount, null));
        var goals = (await app.Goals.GetAllAsync()).ToDictionary(day => day.Goal.ExerciseId);
        Assert.Equal(app.DayNumber - 2, goals["pushup"].Goal.LastBuildDay);
        Assert.Equal((15, 17d), (goals["situp"].Goal.BestSet, goals["situp"].Goal.EstimatedMax));
        Assert.False(goals["situp"].Forecast.IsUnknown);
    }

    [Fact]
    public async Task Following_a_plan_reaches_a_goal_that_nobody_measured()
    {
        await app.Goals.CreateAsync(new GoalDraft("situp", 30, 0) { IsUnknown = true });
        var plan = TestApp.Plan(TestApp.Item("situp"), TestApp.Item("squat"));
        for (var workout = 0; workout < 200 && Assert.Single(await app.Goals.GetAllAsync()).Goal.ReachedDay is null; workout++)
        {
            await Train(plan, Effort.Right, step => (step.IsOpenEnded ? 10 + workout : step.Amount, null));
        }

        Assert.NotNull(Assert.Single(await app.Goals.GetAllAsync()).Goal.ReachedDay);
        Assert.Contains(await app.Log.GetAllAsync(), record => record.ReachedGoal);
    }

    [Fact]
    public async Task Calm_exercises_keep_their_time_and_cardio_is_not_measured()
    {
        var plan = TestApp.Plan(TestApp.Item("tree-pose", 40), TestApp.Item("jumping-jack", 30));
        Assert.All(await app.TargetsAsync(plan), target => Assert.Equal(TargetSource.Fixed, target.Source));
        await Train(plan, Effort.Easy);
        var targets = await app.TargetsAsync(plan);
        Assert.Equal(40, targets[0].Amount);
        Assert.True(targets[1].Amount > 30);
    }

    [Fact]
    public async Task A_goal_can_be_changed_without_losing_the_progress()
    {
        await app.Goals.CreateAsync(new GoalDraft("pushup", 50, 20));
        var id = Assert.Single(await app.Goals.GetAllAsync()).Goal.Id;

        await app.Goals.UpdateAsync(id, new GoalDraft("pushup", 40, 20, GoalPace.Fast), hasNewLevel: false);
        var goal = (await app.Goals.FindAsync(id))!;
        Assert.Equal((40, 20, GoalPace.Fast, (int?)null), (goal.Target, goal.BestSet, goal.Pace, goal.ReachedDay));

        await app.Goals.UpdateAsync(id, new GoalDraft("pushup", 15, 20), hasNewLevel: false);
        Assert.NotNull((await app.Goals.FindAsync(id))!.ReachedDay);

        await app.Goals.UpdateAsync(id, new GoalDraft("pushup", 40, 10), hasNewLevel: true);
        goal = (await app.Goals.FindAsync(id))!;
        Assert.Equal((10, 10d, (int?)null), (goal.BestSet, goal.EstimatedMax, goal.ReachedDay));
        Assert.Single(await app.Goals.GetAllAsync());
    }

    [Fact]
    public async Task The_form_knows_what_was_done_lately()
    {
        await app.StartAsync(TestApp.Plan(TestApp.Item("pushup")));
        await app.FinishAsync(Effort.Right, step => (14, null));
        var form = app.GoalForm.Describe("pushup", await app.GoalForm.LoadAsync());
        Assert.Equal((true, 14, 25), (form.IsKnown, form.CurrentMax, form.Target));
        Assert.False(app.GoalForm.Describe("situp", await app.GoalForm.LoadAsync()).IsKnown);

        var unknown = new GoalDraft("biceps-curl", 10, 0, TargetKilograms: 10) { IsUnknown = true };
        Assert.True(app.GoalForm.Preview(unknown, await app.GoalForm.LoadAsync()).IsComplete);
    }

    [Theory]
    [InlineData(3, 50, MeasureUnit.Reps, 5)]
    [InlineData(5, 50, MeasureUnit.Reps, 10)]
    [InlineData(40, 50, MeasureUnit.Reps, null)]
    [InlineData(25, 120, MeasureUnit.Seconds, 30)]
    public void Far_targets_have_milestones(int best, int target, MeasureUnit unit, int? expected) => Assert.Equal(expected, Milestones.Next(best, target, unit));

    [Fact]
    public async Task The_pages_show_start_today_and_goal()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 4, 6, 8);
        await app.Goals.CreateAsync(new GoalDraft("pushup", 50, 20));
        var id = await app.Plans.SaveUserPlanAsync(Own(TestApp.Item("pushup"), TestApp.Item("squat"), TestApp.Item("biceps-curl", 8), TestApp.Item("tree-pose", 30)));
        await app.Plans.ActivateAsync(id);
        var plan = (await app.Plans.FindAsync(id))!;

        var before = (await app.Catalog.PlanAsync(id))!;
        Assert.NotEmpty(before.StartText);
        Assert.All(before.Workouts[0].Exercises, row => Assert.Empty(row.StartText));
        Assert.Equal("Start: 3 × 12", before.Workouts[0].Exercises[0].NowText);
        Assert.NotEmpty((await app.Today.GetTodayAsync()).Plan!.NoteText);

        await Train(plan, Effort.Right, step => step.IsMeasuring && step.Kilograms is not null ? (step.Amount, Effort.Right) : (step.IsOpenEnded ? 20 : step.Amount, null), days: 0);
        var today = (await app.Today.GetTodayAsync()).Plan!;
        Assert.Equal((true, false, "1 of 18 workouts"), (today.IsDoneToday, today.IsOpen, today.ProgressText));
        Assert.Empty(today.NoteText);

        app.Pass(days: 2);
        foreach (var language in app.Localization.SupportedLanguages)
        {
            app.Localization.SetLanguage(language);
            var detail = (await app.Catalog.PlanAsync(id))!;
            var rows = detail.Workouts[0].Exercises;
            Assert.All(rows, row => Assert.True(row.StartText.Length > 0 && row.NowText.Length > 0, row.ToString()));
            Assert.EndsWith("3 × 15", rows[1].StartText);
            Assert.EndsWith("3 × 16", rows[1].NowText);
            Assert.EndsWith("3 × 8 " + app.Localization.Format("Amount_WithWeight", string.Empty, "2 × 4 kg").Trim(), rows[2].StartText);
            Assert.NotEmpty(rows[0].GoalText);
            Assert.True(detail.Workouts[0].IsNext);
            Assert.Empty(detail.StartText);

            var overview = await app.Today.GetTodayAsync();
            var goal = Assert.Single(overview.Goals);
            IEnumerable<string> texts =
            [
                .. rows.SelectMany(row => new[] { row.StartText, row.NowText, row.GoalText }),
                detail.State!.WeekText, detail.State.WorkoutsText, detail.State.NextText,
                goal.TargetText, goal.ValueText, goal.NextText, goal.StatusText, goal.ProgressText, goal.ForecastText,
                overview.Plan!.Overline, overview.Plan.TimeText, overview.Plan.NoteText, overview.Plan.ProgressText,
            ];
            Assert.All(texts, text => Assert.DoesNotContain(text, character => character is '_' or '{'));
        }
    }

    [Fact]
    public async Task A_goal_outside_the_plan_can_be_taken_in()
    {
        await app.Goals.CreateAsync(new GoalDraft("situp", 50, 20));
        var plan = app.Content.Plans.First(plan => plan.IsAdaptive() && plan.Workouts.SelectMany(workout => workout.Items).All(item => item.ExerciseId != "situp"));
        await app.Plans.ActivateAsync(plan.Id);
        await app.Plans.WorkoutCompletedAsync(plan.Id);
        Assert.True(Assert.Single(await app.Today.GetGoalCardsAsync()).CanTake);

        var id = await app.Editor.SaveWithGoalsAsync(plan.Id, ["situp"]);
        await app.Plans.ContinueWithAsync(id);
        Assert.False(Assert.Single(await app.Today.GetGoalCardsAsync()).CanTake);
        var active = (await app.Plans.GetActiveAsync())!;
        Assert.Equal((id, 1), (active.Plan.Id, active.State.CompletedWorkouts));
        Assert.All(active.Plan.Workouts, workout => Assert.Equal("situp", workout.Items[0].ExerciseId));
        Assert.DoesNotContain(plan.Workouts.SelectMany(workout => workout.Items), item => item.ExerciseId == "situp");
    }

    [Fact]
    public async Task The_active_plan_comes_first_in_the_list()
    {
        var last = (await app.Catalog.PlansAsync(null))[^1];
        await app.Plans.ActivateAsync(last.Id);
        Assert.Equal(last.Id, (await app.Catalog.PlansAsync(null))[0].Id);
    }

    private static TrainingPlan Own(params PlanItem[] items)
    {
        var plan = TestApp.Plan(items);
        plan.Id = string.Empty;
        plan.Name[LocalizationService.AnyLanguage] = "Own";
        plan.Workouts[0].Name[LocalizationService.AnyLanguage] = "A";
        return plan;
    }

    private async Task<(TargetSource Source, int Amount)> Next(TrainingPlan plan)
    {
        var target = Assert.Single(await app.TargetsAsync(plan));
        return (target.Source, target.Amount);
    }

    private async Task Train(TrainingPlan plan, Effort effort, Func<WorkoutStep, (int Amount, Effort? Feel)>? perform = null, int days = 2)
    {
        await app.StartAsync(plan);
        await app.FinishAsync(effort, perform);
        app.Pass(days);
    }
}
