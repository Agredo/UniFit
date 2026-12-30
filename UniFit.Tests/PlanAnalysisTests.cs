using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using Xunit;

namespace UniFit.Tests;

public class PlanAnalysisTests
{
    private readonly TestApp app = new();

    [Fact]
    public async Task Times_and_sets_are_counted()
    {
        // 2 rounds of 10 push-ups: 2 x (10 + 26) seconds and one rest. The second workout is a plank of 60 seconds.
        var plan = Plan(new PlanWorkout { Rounds = 2, RestSeconds = 60, Items = [new PlanItem { ExerciseId = "pushup", Amount = 10 }] }, new PlanWorkout { Rounds = 1, Items = [new PlanItem { ExerciseId = "plank", Amount = 60 }] });

        var state = await app.Planner.LoadAsync();
        var analysis = await app.Analyzer.AnalyzeAsync(plan, state);

        Assert.Equal([132, 60], analysis.WorkoutSeconds.Select(seconds => (int)Math.Round(seconds)));

        // Three times in two weeks each: A B A, B A B.
        Assert.Equal((6, 3 * 132 + 3 * 60d, 14), (analysis.Workouts, Math.Round(analysis.TotalSeconds), analysis.DaysLeft));
        Assert.Equal((2, 4.5), (analysis.Exercises, analysis.SetsPerWeek));
        Assert.Equal(3, analysis.Muscles.Single(volume => volume.Muscle == Muscle.Chest).Sets);
        Assert.Contains(Muscle.Chest, analysis.Primary);
        Assert.Empty(analysis.Primary.Intersect(analysis.Secondary));
        Assert.Equal((3d, 0d), (analysis.StrengthDays, analysis.EnduranceMinutes));
        Assert.Null(analysis.EnergyKcal);

        Assert.Equal(7, (await app.Analyzer.AnalyzeAsync(plan, state, completedWorkouts: 3)).DaysLeft);
        Assert.Equal(0, (await app.Analyzer.AnalyzeAsync(plan, state, completedWorkouts: 9)).DaysLeft);
    }

    [Fact]
    public async Task The_energy_needs_a_weight()
    {
        await app.Profiles.SaveAsync(await app.Profiles.GetAsync(), 80);
        Assert.True((await app.Analyzer.AnalyzeAsync(app.Content.Plans[0], await app.Planner.LoadAsync())).EnergyKcal > 0);
    }

    [Fact]
    public async Task Every_plan_has_an_overview_in_every_language()
    {
        foreach (var language in app.Localization.SupportedLanguages)
        {
            app.Localization.SetLanguage(language);
            foreach (var plan in app.Content.Plans)
            {
                var detail = (await app.Catalog.PlanAsync(plan.Id))!;
                Assert.True(detail.Facts.Count >= 8);
                Assert.All(detail.Facts, row => Assert.False(row.Name.Contains('_') || row.Text.Contains('_') || row.Text.Contains('{'), row.ToString()));
                Assert.NotEmpty(detail.PrimaryMuscles.Concat(detail.SecondaryMuscles));
                Assert.InRange(Math.Max(detail.Strength, Math.Max(detail.Cardio, detail.Mobility)), 1, 5);
            }
        }
    }

    [Fact]
    public async Task A_running_plan_ends_earlier_with_every_workout()
    {
        var plan = app.Content.Plans[0];
        await app.Plans.ActivateAsync(plan.Id);
        var before = await app.Catalog.PlanAsync(plan.Id);
        for (var i = 0; i < plan.DaysPerWeek; i++)
        {
            await app.Plans.WorkoutCompletedAsync(plan.Id);
        }

        Assert.NotEqual(before!.Facts, (await app.Catalog.PlanAsync(plan.Id))!.Facts);
    }

    private static TrainingPlan Plan(params PlanWorkout[] workouts) =>
        new() { Id = "test", Weeks = 2, DaysPerWeek = 3, Workouts = [.. workouts] };
}
