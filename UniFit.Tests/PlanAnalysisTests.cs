using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Profile;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class PlanAnalysisTests
{
    private readonly ContentCatalog content = new();
    private readonly LocalizationService localization = new(new FakeSettings());
    private readonly PlanService plans;
    private readonly ProfileService profiles;
    private readonly PlanAnalyzer analyzer;
    private readonly CatalogPresenter catalog;

    public PlanAnalysisTests()
    {
        var time = new FakeTime();
        var repository = new MemoryRepository();
        var exercises = new ExerciseService(content, localization);
        var workouts = new WorkoutFactory(exercises, localization);
        plans = new PlanService(content, repository, workouts, time);
        profiles = new ProfileService(repository, time);
        analyzer = new PlanAnalyzer(exercises, workouts, plans, profiles);
        catalog = new CatalogPresenter(exercises, plans, workouts, new EquipmentService(repository), analyzer, new DisplayTextService(localization), localization, time);
    }

    [Fact]
    public async Task Times_and_sets_are_counted()
    {
        // 2 rounds of 10 push-ups: 2 x 30 seconds and one rest. The second workout is a plank of 60 seconds.
        var plan = Plan(increase: 0, new PlanWorkout { Rounds = 2, RestSeconds = 60, Items = [new PlanItem { ExerciseId = "pushup", Amount = 10 }] }, new PlanWorkout { Rounds = 1, Items = [new PlanItem { ExerciseId = "plank", Amount = 60 }] });

        var analysis = await analyzer.AnalyzeAsync(plan);

        Assert.Equal((60d, 120d, 90d, 90d), (analysis.ShortestSeconds, analysis.LongestSeconds, analysis.FirstWeekSeconds, analysis.LastWeekSeconds));

        // Three times in two weeks each: A B A, B A B.
        Assert.Equal((6, 3 * 120 + 3 * 60d, 14), (analysis.Workouts, analysis.TotalSeconds, analysis.DaysLeft));
        Assert.Equal((2, 4.5), (analysis.Exercises, analysis.SetsPerWeek));
        Assert.Equal(3, analysis.Muscles.Single(volume => volume.Muscle == Muscle.Chest).Sets);
        Assert.Contains(Muscle.Chest, analysis.Primary);
        Assert.Empty(analysis.Primary.Intersect(analysis.Secondary));
        Assert.Equal((3d, 0d), (analysis.StrengthDays, analysis.EnduranceMinutes));
        Assert.Null(analysis.EnergyKcal);

        Assert.Equal(7, (await analyzer.AnalyzeAsync(plan, completedWorkouts: 3)).DaysLeft);
        Assert.Equal(0, (await analyzer.AnalyzeAsync(plan, completedWorkouts: 9)).DaysLeft);
    }

    [Fact]
    public async Task An_increase_makes_the_last_week_longer()
    {
        var analysis = await analyzer.AnalyzeAsync(Plan(increase: 50, new PlanWorkout { Items = [new PlanItem { ExerciseId = "pushup", Amount = 10 }] }));
        Assert.Equal((30d, 45d, 3 * 30 + 3 * 45d), (analysis.FirstWeekSeconds, analysis.LastWeekSeconds, analysis.TotalSeconds));
    }

    [Fact]
    public async Task The_energy_needs_a_weight()
    {
        await profiles.SaveAsync(await profiles.GetAsync(), 80);
        Assert.True((await analyzer.AnalyzeAsync(content.Plans[0])).EnergyKcal > 0);
    }

    [Fact]
    public async Task Every_plan_has_an_overview_in_every_language()
    {
        foreach (var language in localization.SupportedLanguages)
        {
            localization.SetLanguage(language);
            foreach (var plan in content.Plans)
            {
                var detail = (await catalog.PlanAsync(plan.Id))!;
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
        var plan = content.Plans[0];
        await plans.ActivateAsync(plan.Id);
        var before = await catalog.PlanAsync(plan.Id);
        for (var i = 0; i < plan.DaysPerWeek; i++)
        {
            await plans.WorkoutCompletedAsync(plan.Id);
        }

        Assert.NotEqual(before!.Facts, (await catalog.PlanAsync(plan.Id))!.Facts);
    }

    private static TrainingPlan Plan(int increase, params PlanWorkout[] workouts) =>
        new() { Id = "test", Weeks = 2, DaysPerWeek = 3, WeeklyIncreasePercent = increase, Workouts = [.. workouts] };
}
