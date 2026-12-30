using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using Xunit;

namespace UniFit.Tests;

public class WorkoutTimeTests
{
    private readonly TestApp app = new();

    [Fact]
    public void Repetitions_take_as_long_as_in_the_animation()
    {
        // Get ready for 10 seconds, then 10 times 2.6 seconds, then the break.
        Assert.Equal(10 + 26 + 60, SecondsOf(Step("pushup", 10)), .01);
        Assert.True(SecondsOf(Step("burpee", 10)) > SecondsOf(Step("pushup", 10)));

        // A timed set starts by itself after the break, and nobody gets ready twice for the two sides.
        Assert.Equal(30 + 60, SecondsOf(Step("plank", 30) with { Unit = MeasureUnit.Seconds }), .01);
        Assert.Equal(26 + 60, SecondsOf(Step("pushup", 10) with { Side = 2 }), .01);
    }

    [Fact]
    public async Task A_careful_first_guess_does_not_shorten_the_estimate()
    {
        var workout = await BuildAsync(TestApp.Plan(TestApp.Item("pushup", 20), TestApp.Item("plank", 60)));
        Assert.Contains(workout.Steps, step => step.Amount < step.PlannedAmount);

        var asPlanned = workout.Steps.Select(step => step with { Amount = step.PlannedAmount ?? step.Amount, PlannedAmount = null }).ToList();
        Assert.Equal(app.Estimator.SecondsOf(asPlanned), app.Estimator.SecondsOf(workout.Steps), .01);
    }

    [Fact]
    public async Task The_estimate_follows_how_long_the_user_really_needs()
    {
        var workout = await BuildAsync(TestApp.Plan(TestApp.Item("pushup")));
        var usual = app.Estimator.SecondsOf(workout, []);

        Assert.Equal(usual, app.Estimator.SecondsOf(workout, Records(1.4, 1.4)), .01);
        Assert.Equal(usual * 1.4, app.Estimator.SecondsOf(workout, Records(1.4, 1.2, 1.5)), 1);

        // Tapping through a workout or forgetting to end it says nothing.
        Assert.Equal(usual * 1.2, app.Estimator.SecondsOf(workout, Records(.05, 1.2, 9, 1.2, 1.2)), 1);
        Assert.Equal(usual * 1.6, app.Estimator.SecondsOf(workout, Records(2.5, 2.5, 2.5)), 1);
        Assert.Equal(usual, app.Estimator.SecondsOf(workout, Records(1.4, 1.4, 1.4).Select(record => { record.IsPartial = true; return record; }).ToList()), .01);
    }

    [Fact]
    public async Task A_finished_workout_remembers_what_was_expected_of_it()
    {
        await app.StartAsync(TestApp.Plan(TestApp.Item("pushup")));
        app.Time.Now = app.Time.Now.AddMinutes(5);
        await app.FinishAsync(Effort.Right, step => (8, null));

        var record = Assert.Single(await app.Log.GetAllAsync());
        Assert.Equal(300, record.DurationSeconds);
        Assert.Equal((3 * (10 + (8 * 2.6))) + (2 * 60), record.EstimatedSeconds, 1.0);
    }

    [Fact]
    public async Task Every_workout_of_a_plan_is_listed_with_its_own_time()
    {
        app.Localization.SetLanguage("de");
        var plan = TestApp.Plan(TestApp.Item("pushup"));
        plan.Workouts[0].Name["any"] = "Oberkörper";
        plan.Workouts.Add(new PlanWorkout { Name = { ["any"] = "Beine" }, Rounds = 2, RestSeconds = 60, Items = [TestApp.Item("squat")] });

        var detail = await app.Catalog.DescribeAsync(plan);
        var lines = detail.Facts[0].Text.Split('\n');
        Assert.StartsWith("Oberkörper: ", lines[0]);
        Assert.StartsWith("Beine: ", lines[1]);
        Assert.EndsWith("Oberkörper → Beine → Oberkörper", detail.TurnsText);
        Assert.Empty((await app.Catalog.DescribeAsync(TestApp.Plan(TestApp.Item("pushup")))).TurnsText);
    }

    private static WorkoutStep Step(string exerciseId, int amount) => new(exerciseId, MeasureUnit.Reps, amount, 60, 1, 3);

    /// <param name="paces">1 means exactly as long as expected, the newest first.</param>
    private static List<WorkoutRecord> Records(params double[] paces) =>
        paces.Select(pace => new WorkoutRecord { EstimatedSeconds = 1000, DurationSeconds = (int)(1000 * pace) }).ToList();

    private double SecondsOf(WorkoutStep step) => app.Estimator.SecondsOf([step]);

    private async Task<Workout> BuildAsync(TrainingPlan plan) => app.Planner.Build(plan, plan.Workouts[0], await app.Planner.LoadAsync());
}
