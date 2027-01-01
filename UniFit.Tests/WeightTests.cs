using AgredoApplication.SportScience.Equipment;
using UniFit.Data.Content;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class WeightTests
{
    private readonly ContentCatalog content = new();
    private readonly MemoryRepository repository = new();
    private readonly FakeTime time = new();
    private readonly LocalizationService localization = new(new FakeSettings());
    private readonly ExerciseService exercises;
    private readonly EquipmentService equipment;
    private readonly WorkoutFactory workouts;
    private readonly WorkoutLogService log;
    private readonly WorkoutRunner runner;
    private readonly WorkoutStarter starter;

    public WeightTests()
    {
        exercises = new ExerciseService(content, localization);
        equipment = new EquipmentService(repository);
        workouts = new WorkoutFactory(exercises, localization);
        log = new WorkoutLogService(repository, time);
        runner = new WorkoutRunner(new FakeTicker(), time, new SilentCues());
        starter = new WorkoutStarter(runner, workouts, log, equipment, exercises);
    }

    [Fact]
    public void Only_weights_that_can_be_loaded_evenly_are_offered()
    {
        var options = PlateCalculator.Combine(10, [new PlateStock(2.5, 2), new PlateStock(5, 2)]);
        Assert.Equal(new[] { 10, 15, 20, 25d }, options.Select(option => option.Kilograms));
        Assert.Equal(new[] { new PlateUse(5, 1), new PlateUse(2.5, 1) }, options[^1].Plates);

        // One plate alone cannot be balanced, and two dumbbells need four equal plates.
        Assert.Single(PlateCalculator.Combine(10, [new PlateStock(5, 1)]));
        Assert.Equal(new[] { 2d }, PlateCalculator.Combine(2, [new PlateStock(1.25, 2)], implements: 2).Select(option => option.Kilograms));
        Assert.Equal(new[] { 2, 4.5 }, PlateCalculator.Combine(2, [new PlateStock(1.25, 4)], implements: 2).Select(option => option.Kilograms));
    }

    [Fact]
    public void The_same_weight_uses_as_few_plates_as_possible()
    {
        var option = PlateCalculator.Combine(10, [new PlateStock(2.5, 4), new PlateStock(5, 2)]).Single(o => o.Kilograms == 20);
        Assert.Equal(new[] { new PlateUse(5, 1) }, option.Plates);
    }

    [Fact]
    public void A_large_collection_is_calculated_quickly()
    {
        var plates = new[] { .5, 1.25, 2.5, 5, 10, 15, 20, 25 }.Select(weight => new PlateStock(weight, 20));
        Assert.InRange(PlateCalculator.Combine(20, plates).Count, 100, 5000);
    }

    [Fact]
    public async Task Two_single_dumbbells_of_one_weight_are_a_pair()
    {
        await equipment.AddAsync(EquipmentType.Dumbbell, 10, 1);
        Assert.Empty((await equipment.GetInventoryAsync()).OptionsFor(LoadKind.Pair));

        await equipment.AddAsync(EquipmentType.Dumbbell, 10, 1);
        Assert.Equal(2, Assert.Single(await equipment.GetItemsAsync()).Count);
        Assert.Equal(10, Assert.Single((await equipment.GetInventoryAsync()).OptionsFor(LoadKind.Pair)).Kilograms);
    }

    [Theory]
    [InlineData(null, 0, 5, 8)] // First time: the lightest weight.
    [InlineData(Effort.Right, 9, 10, 10)] // One repetition more.
    [InlineData(Effort.Right, 12, 11, 8)] // Top of the range: next weight, back to the start.
    [InlineData(Effort.Hard, 12, 10, 12)] // Hard: stay.
    [InlineData(Effort.Hard, 6, 5, 8)] // Too heavy.
    [InlineData(Effort.Right, 6, 10, 8)] // A weak day alone changes nothing.
    public void Repetitions_come_before_weight(Effort? effort, int done, double kilograms, int amount)
    {
        var last = effort is null ? null : new LoadedSession(10, [done + 1, done], effort);
        Assert.Equal(new NextLoad(kilograms, amount), LoadProgression.Next(last, 8, MeasureUnit.Reps, [5, 10, 11, 20]));
    }

    [Fact]
    public void A_large_step_needs_extra_repetitions()
    {
        NextLoad After(int done) => LoadProgression.Next(new LoadedSession(10, [done], Effort.Right), 8, MeasureUnit.Reps, [10, 20]);
        Assert.Equal(new NextLoad(10, 13), After(12));
        Assert.Equal(new NextLoad(20, 8), After(16));

        // Nothing heavier is there: more repetitions are all that is left.
        Assert.Equal(new NextLoad(20, 17), LoadProgression.Next(new LoadedSession(20, [16], Effort.Right), 8, MeasureUnit.Reps, [10, 20]));
    }

    [Fact]
    public async Task A_workout_starts_with_a_weight_and_remembers_changes()
    {
        await equipment.AddAsync(EquipmentType.Dumbbell, 5, 2);
        await equipment.AddAsync(EquipmentType.Dumbbell, 8, 2);
        await starter.StartExerciseAsync("biceps-curl");
        Assert.All(runner.Workout!.Steps, step => Assert.Equal(5, step.Kilograms));

        runner.CompleteSet(8);
        runner.SetWeight(8);
        Assert.Equal(new double?[] { 5, 8, 8 }, runner.Workout!.Steps.Select(step => step.Kilograms));

        var view = new WorkoutPresenter(exercises, new DisplayTextService(localization), localization).Describe(runner);
        Assert.Equal((8d, "2 × 8 kg", 2), (view.Kilograms!.Value, view.Weights[1].Text, view.Weights.Count));
    }

    [Fact]
    public async Task Every_weight_says_how_it_is_put_together()
    {
        // The equipment of the first user who asked where the weights come from.
        localization.SetLanguage("de");
        await equipment.AddAsync(EquipmentType.Dumbbell, 2.5, 2);
        await equipment.AddAsync(EquipmentType.DumbbellHandle, 2.65, 2);
        await equipment.AddAsync(EquipmentType.Plate, 1.25, 4);
        await equipment.AddAsync(EquipmentType.Plate, 2.5, 8);
        await equipment.AddAsync(EquipmentType.Plate, 5, 2);
        var inventory = await equipment.GetInventoryAsync();
        var texts = new DisplayTextService(localization);

        var one = inventory.OptionsFor(LoadKind.Single);
        Assert.Equal(new[] { "2,5 kg", "2,65 kg (nur die Stange)", "5,15 kg (je Seite 1,25 kg)", "7,65 kg (je Seite 2,5 kg)", "10,15 kg (je Seite 2,5 kg + 1,25 kg)", "12,65 kg (je Seite 5 kg)" }, one.Take(6).Select(option => texts.WeightWithPlates(option, LoadKind.Single)));
        Assert.Equal(37.65, one[^1].Kilograms);

        // The two plates of 5 kg are not enough for two dumbbells.
        var two = inventory.OptionsFor(LoadKind.Pair);
        Assert.Equal(15.15, two[^1].Kilograms);
        var option = two.Single(option => option.Kilograms == 12.65);
        Assert.Equal("2 × 12,65 kg (je Seite 2 × 2,5 kg)", texts.WeightWithPlates(option, LoadKind.Pair));
        var bar = texts.Bar(option)!;
        Assert.Equal(("2,65 kg", "2,65 kg Stange + 4 × 2,5 kg = 12,65 kg"), (bar.BarText, bar.Formula.Replace('\u00A0', ' ')));
        Assert.Equal(new BarPlates(2.5, 2, "2 × 2,5"), Assert.Single(bar.Side));
        Assert.Null(texts.Bar(one[0]));
        Assert.Empty(texts.Bar(one[1])!.Side);
    }

    [Fact]
    public async Task A_workout_with_weights_begins_with_laying_them_out()
    {
        await equipment.AddAsync(EquipmentType.DumbbellHandle, 2.5, 2);
        await equipment.AddAsync(EquipmentType.Plate, 2.5, 8);
        await equipment.AddAsync(EquipmentType.Plate, 5, 2);
        await equipment.AddAsync(EquipmentType.Bench, 0, 1);
        var presenter = new WorkoutPresenter(exercises, new DisplayTextService(localization), localization);
        WorkoutStep Step(string id, double? kilograms, int round, int side = 0) => new(id, MeasureUnit.Reps, 10, side == 1 ? 8 : 60, round, 2, side, Kilograms: kilograms);
        var steps = new[] { 1, 2 }.SelectMany(round => new[]
        {
            Step("biceps-curl", 12.5, round), Step("goblet-squat", 12.5, round), Step("one-arm-row", 7.5, round, 1), Step("one-arm-row", 7.5, round, 2), Step("pushup", null, round),
        }).ToList();
        await starter.StartAsync(new Workout("Test", steps));

        // The clock waits, and one of the two dumbbells is enough for the goblet squat.
        Assert.Equal(WorkoutPhase.Preparing, runner.Phase);
        time.Now = time.Now.AddMinutes(5);
        var preparation = presenter.Describe(runner).Preparation!;
        Assert.Equal(new[] { "2 × 12.5 kg", "7.5 kg" }, preparation.Weights.Select(weight => weight.Weight));
        Assert.Equal(new[] { new BarPlates(2.5, 2, "2 × 2.5") }, preparation.Weights[0].Bar!.Side);
        Assert.Contains(", ", preparation.Weights[0].Exercises);
        Assert.NotEmpty(preparation.Changes);
        Assert.Contains("2", preparation.Rounds);

        runner.Begin();
        var view = presenter.Describe(runner);
        Assert.Null(view.Preparation);
        Assert.Equal("Round 1 of 2 · Exercise 1 of 4", view.StepText);

        // In the break: nothing to change for the squat, but for the row.
        runner.CompleteSet(10);
        Assert.DoesNotContain("Change", presenter.Describe(runner).PlateText);
        runner.SkipRest();
        runner.CompleteSet(10);
        view = presenter.Describe(runner);
        Assert.Contains("Change", view.PlateText);
        Assert.Equal(("Round 1 of 2 · Exercise 3 of 4", "2.5 kg bar + 2 × 2.5 kg = 7.5 kg"), (view.StepText, view.Bar!.Formula.Replace('\u00A0', ' ')));

        // The second side is announced before and during the change.
        runner.SkipRest();
        Assert.Equal(localization["Workout_NextSide"], presenter.Describe(runner).NextText);
        runner.CompleteSet(10);
        view = presenter.Describe(runner);
        Assert.Equal((localization["Workout_ChangeSide"], "Round 1 of 2 · Exercise 3 of 4"), (view.Hint, view.StepText));
        runner.SkipRest();
        runner.CompleteSet(10);
        runner.SkipRest();
        runner.CompleteSet(10);
        Assert.Equal("Round 2 of 2 · Exercise 1 of 4", presenter.Describe(runner).StepText);

        // Getting ready does not count as training.
        runner.FinishEarly();
        Assert.Equal(0, runner.ElapsedSeconds);
    }

    [Fact]
    public async Task The_next_session_continues_where_the_last_one_ended()
    {
        await equipment.AddAsync(EquipmentType.Dumbbell, 5, 2);
        await equipment.AddAsync(EquipmentType.Dumbbell, 6, 2);
        await log.AddAsync(new WorkoutRecord
        {
            Effort = Effort.Right,
            Sets = [new SetRecord { ExerciseId = "biceps-curl", Done = 12, Kilograms = 5 }, new SetRecord { ExerciseId = "biceps-curl", Done = 12, Kilograms = 5 }],
        });

        var workout = await starter.WithWeightsAsync(workouts.FromExercise("biceps-curl"));
        Assert.All(workout.Steps, step => Assert.Equal((6d, 8), (step.Kilograms!.Value, step.Amount)));
    }

    [Fact]
    public async Task Without_equipment_a_workout_still_starts()
    {
        await starter.StartExerciseAsync("goblet-squat");
        Assert.All(runner.Workout!.Steps, step => Assert.Null(step.Kilograms));
    }

    [Fact]
    public void Suggestions_use_what_is_there_and_nothing_else()
    {
        var suggestions = new PlanSuggestionService(content, workouts, new WorkoutTimeEstimator(content), new DisplayTextService(localization), localization);
        var inventory = new Inventory([new EquipmentItem { Type = EquipmentType.Dumbbell, Kilograms = 10, Count = 2 }]);

        foreach (var focus in Enum.GetValues<PlanCategory>())
        {
            foreach (var days in new[] { 2, 4 })
            {
                var used = suggestions.Suggest(new PlanWish(focus, 3, days, 45, UseWeights: true), inventory).Workouts.SelectMany(w => w.Items).Select(i => exercises.Get(i.ExerciseId)).ToList();
                Assert.All(used, exercise => Assert.True(inventory.CanDo(exercise), exercise.Id));
                Assert.True(focus != PlanCategory.Strength || used.Count(exercise => exercise.Load != LoadKind.None) >= 4, $"{focus} {days}");
            }

            var plain = suggestions.Suggest(new PlanWish(focus, 3, 3, 45), inventory);
            Assert.All(plain.Workouts.SelectMany(w => w.Items), item => Assert.Equal(LoadKind.None, exercises.Get(item.ExerciseId).Load));
        }
    }

    [Fact]
    public void Every_exercise_with_a_weight_shows_it()
    {
        Assert.Equal(28, content.Exercises.Count(exercise => exercise.Load != LoadKind.None));
        Assert.All(content.Exercises, exercise => Assert.Equal(exercise.Load != LoadKind.None, content.Find(exercise.Id)!.Held is not null));

        // The barbell must have a place to go when a set fails.
        Assert.Equal(new[] { "barbell-squat", "bench-press" }, content.Exercises.Where(e => e.Needs.Contains(EquipmentType.Rack)).Select(e => e.Id).Order());
    }

    [Fact]
    public async Task Wrong_weights_are_rejected_and_things_can_be_switched_off()
    {
        var presenter = new EquipmentPresenter(equipment, new DisplayTextService(localization), localization);
        Assert.NotNull(await presenter.AddAsync(nameof(EquipmentType.Plate), "abc", 2));
        Assert.Null(await presenter.AddAsync(nameof(EquipmentType.Barbell), "7,5", 1));
        Assert.Null(await presenter.AddAsync(nameof(EquipmentType.Plate), "1.25", 2));
        Assert.Equal("7.5 kg · 10 kg", Assert.Single((await presenter.GetAsync()).Loads).Weights);

        await equipment.SetAvailableAsync(EquipmentType.Bench, true);
        await equipment.SetAvailableAsync(EquipmentType.Bench, true);
        Assert.True((await presenter.GetAsync()).HasBench);
        await equipment.SetAvailableAsync(EquipmentType.Bench, false);
        Assert.False((await presenter.GetAsync()).HasBench);
    }

    [Fact]
    public void Every_type_and_load_has_a_text()
    {
        foreach (var language in localization.SupportedLanguages)
        {
            localization.SetLanguage(language);
            var texts = Enum.GetValues<EquipmentType>().Select(type => localization[$"Equipment_{type}"])
                .Concat(Enum.GetValues<LoadKind>().Where(kind => kind != LoadKind.None).Select(kind => localization[$"Load_{kind}"]));
            Assert.All(texts, text => Assert.DoesNotContain('_', text));
        }
    }
}
