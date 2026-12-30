using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using Xunit;

namespace UniFit.Tests;

public class MuscleFilterTests
{
    private readonly TestApp app = new();

    [Fact]
    public void The_list_begins_with_exercises_made_for_the_muscle()
    {
        foreach (var region in Enum.GetValues<BodyRegion>())
        {
            var muscles = app.Catalog.MusclesOf(region.ToString(), []);
            var cards = app.Catalog.Exercises(null, null, muscles);
            Assert.NotEmpty(cards);
            Assert.All(cards, card => Assert.Contains(card.PrimaryMuscles.Concat(card.SecondaryMuscles), muscle => muscles.Contains(muscle)));

            var made = cards.Select(card => card.PrimaryMuscles.Any(muscles.Contains)).ToList();
            Assert.Equal(made.OrderDescending(), made);
            Assert.Equal(app.Content.Exercises.Count(exercise => exercise.PrimaryMuscles.Concat(exercise.SecondaryMuscles).Any(muscles.Contains)), cards.Count);
        }

        Assert.Equal(app.Content.Exercises.Count, app.Catalog.Exercises(null, null, []).Count);
    }

    [Fact]
    public void Muscles_and_other_filters_work_together()
    {
        var cards = app.Catalog.Exercises(null, "none", [Muscle.Chest]);
        Assert.NotEmpty(cards);
        Assert.All(cards, card => Assert.Equal(LoadKind.None, app.Exercises.Get(card.Id).Load));
        Assert.True(cards.Count < app.Catalog.Exercises(null, null, [Muscle.Chest]).Count);
    }

    [Fact]
    public async Task What_the_running_plan_leaves_out_can_be_chosen()
    {
        Assert.Empty(await app.Catalog.MissingInPlanAsync());
        Assert.DoesNotContain(app.Catalog.RegionFilters(false), option => option.Key == "missing");

        var id = await app.Plans.SaveUserPlanAsync(Plan(Workout("Oberkörper", "pushup")));
        await app.Plans.ActivateAsync(id);
        var missing = await app.Catalog.MissingInPlanAsync();
        Assert.Contains(Muscle.Calves, missing);
        Assert.DoesNotContain(Muscle.Chest, missing);
        Assert.Equal(missing, app.Catalog.MusclesOf(app.Catalog.RegionFilters(true)[1].Key, missing));
    }

    [Fact]
    public async Task Every_text_exists_in_every_language()
    {
        foreach (var language in app.Localization.SupportedLanguages)
        {
            app.Localization.SetLanguage(language);
            Assert.All(app.Catalog.RegionFilters(true), option => Assert.DoesNotContain('_', option.Name));
            Assert.DoesNotContain('_', app.Catalog.MuscleFilterText(null, [Muscle.Calves], 3));
        }

        Assert.Empty(app.Catalog.MuscleFilterText(null, [], 3));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Suggestions_close_every_gap_that_can_be_closed()
    {
        foreach (var plan in app.Content.Plans)
        {
            var workouts = plan.Workouts.Select(workout => new PlanWorkout { Items = [.. workout.Items] }).ToList();
            var before = await app.Gaps.FindAsync(workouts);
            foreach (var exercise in before.Exercises)
            {
                Assert.NotEmpty(exercise.Muscles);
                workouts[app.Gaps.WorkoutFor(exercise.ExerciseId, workouts)].Items.Add(app.Editor.CreateItem(exercise.ExerciseId));
            }

            var after = await app.Gaps.FindAsync(workouts);
            Assert.Empty(after.Exercises);
            Assert.Equal(before.Unreachable.Order(), after.Muscles.Order());
            Assert.All(workouts, workout => Assert.Equal(workout.Items.Count, workout.Items.DistinctBy(item => item.ExerciseId).Count()));
        }
    }

    [Fact]
    public async Task A_strength_plan_without_the_back_says_so()
    {
        Assert.False((await app.Gaps.FindAsync([Workout("A", "pushup")])).ShouldBeBalanced);

        var found = await app.Gaps.FindAsync([Workout("A", "pushup", "squat", "situp", "plank")]);
        Assert.True(found.ShouldBeBalanced);
        Assert.Equal((BodyRegion.Back, true), (found.Gaps[0].Region, found.Gaps[0].IsWholeRegion));
        Assert.Contains(app.Exercises.Get(found.Exercises[0].ExerciseId).PrimaryMuscles, muscle => BodyRegion.Back.Muscles().Contains(muscle));
    }

    [Fact]
    public async Task Suggestions_use_the_equipment_that_is_there()
    {
        PlanWorkout[] workouts = [Workout("A", "pushup", "squat", "situp")];
        Assert.Contains(Muscle.Biceps, (await app.Gaps.FindAsync(workouts)).Unreachable);

        await app.OwnAsync(EquipmentType.Dumbbell, 2, 10);
        var found = await app.Gaps.FindAsync(workouts);
        Assert.DoesNotContain(Muscle.Biceps, found.Unreachable);
        Assert.Contains(found.Exercises, exercise => app.Exercises.Get(exercise.ExerciseId).Load != LoadKind.None);
    }

    [Fact]
    public void An_exercise_goes_to_the_workout_it_belongs_to()
    {
        PlanWorkout[] split = [Workout("Oberkörper", "pushup", "pike-pushup"), Workout("Beine", "squat", "glute-bridge", "wall-sit")];
        Assert.Equal(1, app.Gaps.WorkoutFor("calf-raise", split));
        Assert.Equal(0, app.Gaps.WorkoutFor("diamond-pushup", split));

        // Neither has one like it, so the shorter one gets it.
        Assert.Equal(0, app.Gaps.WorkoutFor("superman", split));
    }

    private PlanWorkout Workout(string name, params string[] ids) => new() { Name = { ["any"] = name }, Items = ids.Select(app.Editor.CreateItem).ToList() };

    private static TrainingPlan Plan(params PlanWorkout[] workouts) => new() { Weeks = 4, DaysPerWeek = 2, Workouts = [.. workouts] };
}
