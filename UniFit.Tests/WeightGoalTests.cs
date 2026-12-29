using AgredoApplication.SportScience.Strength;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Goals;
using UniFit.Services.Presentation;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class WeightGoalTests
{
    private static readonly GoalDraft Lunges = new("dumbbell-lunge", 10, 10, TargetKilograms: 15, CurrentKilograms: 10);

    /// <summary>A plan that trains the goal and nothing else.</summary>
    private static readonly TrainingPlan Plan = TestApp.Plan(TestApp.Item("dumbbell-lunge"));

    private readonly TestApp app = new();

    [Fact]
    public void Exercises_with_weights_and_one_sided_ones_can_be_goals()
    {
        var ids = app.Exercises.GoalCandidates.Select(exercise => exercise.Id).ToHashSet();
        Assert.All(app.Exercises.All.Where(exercise => exercise.Load != LoadKind.None), exercise => Assert.Contains(exercise.Id, ids));
        Assert.Contains("side-plank", ids);
        Assert.DoesNotContain("tree-pose", ids);
    }

    [Fact]
    public void The_estimated_maximum_works_in_both_directions()
    {
        Assert.Equal(40, RepetitionMaximum.Of(30, 10), 6);
        Assert.Equal(10, RepetitionMaximum.RepetitionsWith(40, 30), 6);
        Assert.Equal(30, RepetitionMaximum.WeightFor(40, 10), 6);
        Assert.Equal(0, RepetitionMaximum.RepetitionsWith(40, 50));
    }

    [Theory]
    [InlineData(GoalPace.Reliable, new[] { 5, 7.5, 10, 12.5, 15 })]
    [InlineData(GoalPace.Fast, new[] { 5, 7.5, 10, 12.5, 15 })]
    [InlineData(GoalPace.Reliable, new[] { 10d, 20d })] // One large step, and the exact target weight does not exist.
    public async Task Following_the_plan_reaches_the_target_weight(GoalPace pace, double[] weights)
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, weights);
        await app.Goals.CreateAsync(Lunges with { Pace = pace });
        var days = await Simulate(400);

        Assert.InRange(days, 5, 300);
        Assert.Contains((await app.Log.GetAllAsync()).SelectMany(record => record.Sets), set => set is { Kilograms: >= 15, Done: >= 10 });
    }

    [Fact]
    public async Task The_first_session_is_easier_than_what_was_entered()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 5, 7.5, 10, 12.5, 15);
        await app.Goals.CreateAsync(Lunges);
        var work = await Next();
        Assert.Equal((DayKind.Build, 7.5, 10, 3), (work.Kind, work.Kilograms!.Value, work.Amount, work.Sets));
    }

    [Fact]
    public async Task Whoever_trains_again_the_next_day_gets_less()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 10, 15);
        await app.Goals.CreateAsync(Lunges);
        await Train(Effort.Right);
        app.Pass(days: 1);
        Assert.Equal((DayKind.Light, 2), ((await Next()).Kind, (await Next()).Sets));

        app.Pass(days: 1);
        Assert.Equal((DayKind.Build, 3), ((await Next()).Kind, (await Next()).Sets));
    }

    [Fact]
    public async Task A_light_weight_or_too_few_repetitions_do_not_reach_the_goal()
    {
        await app.Goals.CreateAsync(Lunges);
        var id = (await Day()).Goal.Id;
        Assert.False(await app.Goals.ApplyAsync(id, Outcome(new PerformedSet(20, 12.5), new PerformedSet(9, 15))));
        Assert.InRange((await Day()).Progress, .9, 1);
        Assert.True(await app.Goals.ApplyAsync(id, Outcome(new PerformedSet(10, 17.5))));
        Assert.Equal(1, (await Day()).Progress);
    }

    [Fact]
    public void The_weaker_side_counts()
    {
        SetRecord Side(int done, double kilograms) => new() { ExerciseId = "one-arm-row", Done = done, Kilograms = kilograms };
        var sets = PerformedSets.Of([Side(12, 20), Side(9, 20), Side(10, 22), Side(10, 20), Side(10, 22)], app.Exercises.Get("one-arm-row"));
        Assert.Equal(new[] { new PerformedSet(9, 20), new PerformedSet(10, 20) }, sets);
    }

    [Fact]
    public async Task A_missed_hard_session_goes_back_to_the_lighter_weight()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 10, 12.5, 15);
        await app.Goals.CreateAsync(Lunges);
        await app.Log.AddAsync(Record(12.5, 10, 7, Effort.Hard));
        app.Pass(days: 2);
        var work = await Next();
        Assert.Equal((10d, 10), (work.Kilograms!.Value, work.Amount));
    }

    [Fact]
    public async Task The_workout_keeps_the_weight_of_the_goal()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 5, 7.5, 10, 15);
        await app.Log.AddAsync(Record(5, 12, 12, Effort.Right, -10));
        await app.Goals.CreateAsync(Lunges);

        await app.StartAsync(Plan);
        Assert.All(app.Runner.Workout!.Steps, step => Assert.Equal((7.5, 10), (step.Kilograms!.Value, step.Amount)));
        Assert.Equal(4, app.Runner.Workout.Loads["dumbbell-lunge"].Count);
        Assert.Contains("2 × 15 kg", Assert.Single(await app.Today.GetGoalCardsAsync()).TargetText);
        Assert.EndsWith("2 × 7.5 kg", app.Texts.Target(await Next()));
    }

    [Fact]
    public async Task Without_equipment_the_goal_still_works_and_shows_its_weight()
    {
        await app.Goals.CreateAsync(Lunges);
        await app.StartAsync(Plan);
        var workout = app.Runner.Workout!;
        Assert.Equal(10, Assert.Single(workout.Loads["dumbbell-lunge"]).Kilograms);
        Assert.Equal((10d, 7), (workout.Steps[0].Kilograms!.Value, workout.Steps[0].Amount));
    }

    [Fact]
    public async Task A_missing_weight_is_named_before_and_after_saving()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 5, 10);
        var form = app.GoalForm;
        var source = await form.LoadAsync();
        Assert.True(form.Preview(Lunges, source).HasWarning);
        Assert.False(form.Preview(Lunges with { TargetKilograms = 10, CurrentKilograms = 5 }, source).HasWarning);
        Assert.True(form.Preview(Lunges, GoalFormSource.Empty).HasWarning);
        Assert.False(form.Preview(new GoalDraft("situp", 50, 10), source).HasWarning);

        await app.Goals.CreateAsync(Lunges);
        Assert.Contains("2 × 15 kg", (await app.Today.GetGoalCardsAsync())[0].StatusText);
    }

    [Fact]
    public async Task The_form_starts_with_the_last_session()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 5, 10, 15);
        var form = app.GoalForm;
        await app.Log.AddAsync(Record(10, 12, 11, Effort.Right));
        var lunge = form.Describe("dumbbell-lunge", await form.LoadAsync());
        Assert.Equal((10d, 11, 15d), (lunge.CurrentWeight!.Kilograms, lunge.CurrentMax, lunge.TargetWeight!.Kilograms));
        Assert.Equal(3, lunge.CurrentWeights.Count);
        Assert.False(form.Preview(new GoalDraft("dumbbell-lunge", 10, 8), GoalFormSource.Empty).IsComplete);

        foreach (var exercise in app.Exercises.GoalCandidates.Where(exercise => exercise.Load != LoadKind.None))
        {
            var empty = form.Describe(exercise.Id, GoalFormSource.Empty);
            Assert.True(empty.TargetWeight!.Kilograms > empty.CurrentWeight!.Kilograms, exercise.Id);
        }
    }

    [Fact]
    public async Task A_reached_goal_is_kept_and_can_be_raised()
    {
        await app.OwnAsync(EquipmentType.Dumbbell, 2, 10, 15, 17);
        await app.Goals.CreateAsync(Lunges with { CurrentKilograms = 15 });
        var day = await Day();
        var work = await Next();
        Assert.Equal((DayKind.Maintain, 1, 15d, 17d), (work.Kind, work.Sets, work.Kilograms!.Value, day.NextKilograms!.Value));

        await app.Goals.RaiseTargetAsync(day.Goal.Id);
        Assert.Equal((17d, 10, (int?)null), (day.Goal.TargetKilograms!.Value, day.Goal.Target, day.Goal.ReachedDay));
    }

    [Fact]
    public async Task The_chart_puts_different_weights_on_one_line()
    {
        await app.Goals.CreateAsync(Lunges);
        var goal = (await Day()).Goal;
        foreach (var (day, kilograms, done) in new[] { (0, 10d, 10), (2, 10d, 20), (4, 15d, 10) })
        {
            var record = Record(kilograms, done, done, Effort.Right, day);
            record.GoalId = goal.Id;
            await app.Log.AddAsync(record);
        }

        var bests = (await app.Statistics.GetGoalHistoryAsync(goal)).Bests;
        Assert.Equal(new[] { 10, 12.5, 15 }, bests.Select(best => Math.Round(best, 6)));
    }

    [Theory]
    [InlineData(25, MeasureUnit.Reps)]
    [InlineData(30, MeasureUnit.Reps)]
    [InlineData(110, MeasureUnit.Seconds)]
    public void A_large_step_is_possible_with_many_repetitions(int from, MeasureUnit unit)
    {
        var last = new LoadedSession(10, [from], Effort.Right);
        for (var session = 0; session < 40 && last.Kilograms < 20; session++)
        {
            var next = LoadProgression.Next(last, from, unit, [10, 20]);
            last = new LoadedSession(next.Kilograms, [next.Amount], Effort.Right);
        }

        Assert.Equal(20, last.Kilograms);
    }

    private async Task<GoalDay> Day() => Assert.Single(await app.Goals.GetAllAsync());

    private SessionOutcome Outcome(params PerformedSet[] sets) =>
        new(DayKind.Build, "dumbbell-lunge", 10, sets.Select(set => set.Amount).ToList(), Effort.Right, DateOnly.FromDayNumber(app.DayNumber)) { Performed = sets };

    private WorkoutRecord Record(double kilograms, int prescribed, int done, Effort effort, int daysFromNow = 0) => new()
    {
        Day = app.DayNumber + daysFromNow,
        FinishedAtUnixSeconds = app.Time.Now.AddDays(daysFromNow).ToUnixTimeSeconds(),
        Effort = effort,
        Sets = [new SetRecord { ExerciseId = "dumbbell-lunge", Prescribed = prescribed, Done = done, Kilograms = kilograms }],
    };

    private async Task<ExerciseTarget> Next() => Assert.Single(await app.TargetsAsync(Plan));

    private async Task Train(Effort effort)
    {
        if ((await Next()).Kind != DayKind.Light)
        {
            await app.StartAsync(Plan);
            await app.FinishAsync(effort);
        }
    }

    /// <summary>Someone who trains when it is planned and finds the sets right.</summary>
    private async Task<int> Simulate(int maxDays)
    {
        for (var day = 0; day < maxDays; day++)
        {
            await Train(Effort.Right);
            if ((await Day()).Goal.ReachedDay is not null)
            {
                return day;
            }

            app.Pass(days: 1);
        }

        return maxDays;
    }
}
