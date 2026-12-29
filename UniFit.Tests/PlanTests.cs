using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class PlanTests
{
    private readonly ContentCatalog content = new();
    private readonly ExerciseService exercises;
    private readonly PlanService plans;
    private readonly WorkoutFactory workouts;
    private readonly PlanSuggestionService suggestions;
    private readonly PlanEditorService editor;

    public PlanTests()
    {
        var localization = new LocalizationService(new FakeSettings());
        exercises = new ExerciseService(content, localization);
        workouts = new WorkoutFactory(exercises, localization);
        plans = new PlanService(content, new MemoryRepository(), new FakeTime());
        suggestions = new PlanSuggestionService(content, workouts, plans, new DisplayTextService(localization), localization);
        editor = new PlanEditorService(plans, suggestions, exercises, new EquipmentService(new MemoryRepository()), localization);
    }

    [Fact]
    public void Every_wish_gives_a_plan_that_fits()
    {
        foreach (var focus in Enum.GetValues<PlanCategory>())
        {
            foreach (var level in new[] { 1, 2, 3 })
            {
                foreach (var days in Enumerable.Range(1, 7))
                {
                    foreach (var minutes in new[] { 5, 10, 20, 45 })
                    {
                        var wish = new PlanWish(focus, level, days, minutes);
                        Check(wish, suggestions.Suggest(wish, Inventory.Empty));
                    }
                }
            }
        }
    }

    [Fact]
    public void Several_focuses_share_the_plan()
    {
        PlanWish Wish(int days) => new(PlanCategory.Legs, 2, days, 30) { MoreFocuses = [PlanCategory.Core] };

        // With enough days each focus has its own workouts, otherwise every workout trains both.
        var separate = suggestions.Suggest(Wish(4), Inventory.Empty);
        Assert.Equal(4, separate.Workouts.Count);
        Assert.All(separate.Workouts.Where((_, index) => index % 2 == 1), workout => Assert.All(workout.Items.Take(3), item => Assert.Equal(ExerciseCategory.Core, exercises.Get(item.ExerciseId).Category)));

        var mixed = suggestions.Suggest(Wish(2), Inventory.Empty);
        Assert.All(mixed.Workouts, workout => Assert.True(workout.Items.Select(item => exercises.Get(item.ExerciseId).Category).Distinct().Count() >= 2));
        Check(Wish(2), mixed);
        Check(Wish(4), separate);
    }

    [Fact]
    public void Goals_come_first_in_every_workout()
    {
        string[] goals = ["situp", "pushup"];
        Assert.Equal([PlanCategory.Core, PlanCategory.Strength], suggestions.FocusesOf(goals));
        foreach (var focus in Enum.GetValues<PlanCategory>())
        {
            var plan = suggestions.Suggest(new PlanWish(focus, 2, 3, 30) { GoalExerciseIds = goals }, Inventory.Empty);
            Assert.True(plan.IsAdaptive());
            Assert.All(plan.Workouts, workout => Assert.Equal(goals, workout.Items.Take(2).Select(item => item.ExerciseId)));
            Assert.All(plan.Workouts, workout => Assert.Equal(workout.Items.Count, workout.Items.Select(item => item.ExerciseId).Distinct().Count()));
        }
    }

    [Fact]
    public async Task A_missing_muscle_is_named_with_an_exercise_for_it()
    {
        PlanWorkout Workout(params string[] ids) => new() { Items = ids.Select(editor.CreateItem).ToList() };

        Assert.Null(await editor.FindGapAsync([Workout("pushup")]));
        var gap = (await editor.FindGapAsync([Workout("pushup", "squat", "situp", "plank")]))!;
        Assert.Contains(gap.Muscle, exercises.Get(gap.ExerciseId).PrimaryMuscles);
        Assert.DoesNotContain(gap.ExerciseId, new[] { "pushup", "squat", "situp", "plank" });
    }

    [Fact]
    public async Task An_own_plan_can_be_saved_changed_followed_and_deleted()
    {
        editor.StartEmpty();
        Assert.False(editor.CanSave(editor.Draft.Workouts));

        var workout = editor.CreateWorkout(1);
        workout.Items.Add(editor.CreateItem("pushup"));
        workout.Items.Add(editor.CreateItem("plank"));
        var id = await editor.SaveAsync("  Mein Plan ", 4, 2, isAdaptive: true, [workout, editor.CreateWorkout(2)]);

        var saved = (await plans.FindAsync(id))!;
        Assert.Equal("Mein Plan", saved.Name[LocalizationService.AnyLanguage]);
        Assert.Single(saved.Workouts);
        Assert.Equal(PlanCategory.Strength, saved.Category);

        await editor.StartFromPlanAsync(id);
        Assert.True(editor.IsExisting);
        Assert.Equal(id, await editor.SaveAsync("Neu", 4, 2, isAdaptive: false, editor.Draft.Workouts));
        Assert.Single(await plans.GetPlansAsync(), plan => plans.IsUserPlan(plan.Id));

        await plans.ActivateAsync(id);
        Assert.NotNull(await plans.GetActiveAsync());
        await plans.DeleteUserPlanAsync(id);
        Assert.Null(await plans.GetActiveAsync());
        Assert.Null(await plans.FindAsync(id));
    }

    [Fact]
    public async Task A_suggested_plan_keeps_its_category()
    {
        await editor.StartFromSuggestionAsync(new PlanWish(PlanCategory.Strength, 1, 3, 20));
        var id = await editor.SaveAsync("Strong", 6, 3, isAdaptive: true, editor.Draft.Workouts);
        Assert.Equal(PlanCategory.Strength, (await plans.FindAsync(id))!.Category);
    }

    [Fact]
    public async Task Copying_a_built_in_plan_leaves_the_original_alone()
    {
        var original = content.Plans[0];
        var amount = original.Workouts[0].Items[0].Amount;

        await editor.StartFromPlanAsync(original.Id);
        Assert.False(editor.IsExisting);
        editor.Draft.Workouts[0].Items[0].Amount = amount + 50;
        var id = await editor.SaveAsync("Copy", 4, 3, isAdaptive: true, editor.Draft.Workouts);

        Assert.NotEqual(original.Id, id);
        Assert.Equal(amount, original.Workouts[0].Items[0].Amount);
    }

    private void Check(PlanWish wish, TrainingPlan plan)
    {
        Assert.NotEmpty(plan.Workouts);
        foreach (var workout in plan.Workouts)
        {
            Assert.True(workout.Items.Count >= 3, $"{wish}: only {workout.Items.Count} exercises");
            Assert.Equal(workout.Items.Count, workout.Items.Select(item => item.ExerciseId).Distinct().Count());
            Assert.All(workout.Items, item => Assert.True(exercises.Get(item.ExerciseId).Level <= wish.Level));

            // Three exercises are the minimum, so very short wishes may run over.
            var minutes = plans.EstimateMinutes(workouts.FromPlan(plan, workout));
            Assert.True(minutes <= wish.MinutesPerWorkout || (workout.Items.Count == 3 && workout.Rounds == 1), $"{wish}: {minutes} min");
        }

        if (wish is { Focus: PlanCategory.Strength, DaysPerWeek: >= 4 })
        {
            Assert.DoesNotContain(plan.Workouts[0].Items, item => exercises.Get(item.ExerciseId).Category == ExerciseCategory.Legs);
        }
    }
}
