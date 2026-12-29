using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class GoalFormPresenter(
    IGoalService goals,
    IExerciseService exercises,
    IEquipmentService equipment,
    IWorkoutLogService log,
    IDisplayTextService texts,
    ILocalizationService localization,
    TimeProvider time) : IGoalFormPresenter
{
    private sealed record Numbers(int Target, int CurrentMax, int Step, int Minimum, int Maximum);

    private const int RecentDays = 42;
    private const int GuessedShare = 3;

    private static readonly Numbers WithoutWeight = new(0, 0, 5, 5, 999);

    // Fewer than five repetitions would mean training close to the maximum weight, which is risky alone.
    private static readonly Numbers Repetitions = new(10, 8, 1, 5, 30);
    private static readonly Numbers Seconds = new(30, 20, 5, 10, 120);

    public async Task<GoalFormSource> LoadAsync()
    {
        var records = await log.GetAllAsync();
        var sessions = exercises.GoalCandidates
            .Where(exercise => exercise.Load != LoadKind.None)
            .Select(exercise => (exercise.Id, Last: LoadHistory.Last(records, exercise.Id)))
            .Where(entry => entry.Last is not null)
            .ToDictionary(entry => entry.Id, entry => entry.Last!);
        var recent = records.Where(record => record.Day >= time.Today().DayNumber - RecentDays).SelectMany(record => record.Sets).ToList();
        var bests = exercises.GoalCandidates
            .Where(exercise => exercise.Load == LoadKind.None)
            .Select(exercise => (exercise.Id, Best: PerformedSets.Of(recent, exercise).Select(set => set.Amount).DefaultIfEmpty(0).Max()))
            .Where(entry => entry.Best > 0)
            .ToDictionary(entry => entry.Id, entry => entry.Best);
        return new GoalFormSource(await equipment.GetInventoryAsync(), sessions, bests);
    }

    public GoalForm Describe(string exerciseId, GoalFormSource source)
    {
        var exercise = exercises.Get(exerciseId);
        if (exercise.Load == LoadKind.None)
        {
            int? best = source.Bests.TryGetValue(exerciseId, out var done) ? done : null;
            var target = Milestones.SuggestTarget(best, exercise.Level, exercise.Measure);
            return new GoalForm(false, target, best ?? target / GuessedShare, WithoutWeight.Step, WithoutWeight.Minimum, WithoutWeight.Maximum, [], [], null, null, best is not null);
        }

        var last = source.Sessions.GetValueOrDefault(exerciseId);
        var own = OwnWeights(exercise, source);
        var common = CommonWeights.For(exercise.Load);
        IEnumerable<double> known = own.Count > 0 ? own : common;
        if (last is not null)
        {
            known = known.Append(last.Kilograms).Distinct().Order();
        }

        var currentWeights = known.Select(weight => ToChoice(weight, exercise)).ToList();
        var targetWeights = own.Concat(common).Distinct().Order()
            .Select(weight => own.Count == 0 || own.Contains(weight)
                ? ToChoice(weight, exercise)
                : new WeightChoice(weight, localization.Format("GoalEditor_NotOwned", texts.Weight(weight, exercise.Load))))
            .ToList();

        var current = currentWeights.FirstOrDefault(choice => choice.Kilograms == last?.Kilograms) ?? currentWeights[0];
        var numbers = exercise.Measure == MeasureUnit.Seconds ? Seconds : Repetitions;
        return new GoalForm(
            true,
            numbers.Target,
            last?.Done.Max() ?? numbers.CurrentMax,
            numbers.Step,
            numbers.Minimum,
            numbers.Maximum,
            targetWeights,
            currentWeights,
            TargetAbove(current.Kilograms, own, targetWeights),
            current,
            last is not null);
    }

    public GoalPreview Preview(GoalDraft draft, GoalFormSource source)
    {
        var exercise = exercises.Get(draft.ExerciseId);
        var isComplete = exercise.Load == LoadKind.None || (draft.TargetKilograms is not null && (draft.IsUnknown || draft.CurrentKilograms is not null));
        return new GoalPreview(
            texts.Amount(draft.Target, exercise),
            texts.Amount(draft.CurrentMax, exercise),
            isComplete ? texts.Forecast(goals.Preview(draft)) : string.Empty,
            draft.TargetKilograms is { } target ? WarningOf(exercise, target, source) : string.Empty,
            isComplete);
    }

    /// <summary>The next own weight, otherwise the next one that can be bought.</summary>
    private static WeightChoice TargetAbove(double current, IReadOnlyList<double> own, List<WeightChoice> choices) =>
        choices.FirstOrDefault(choice => choice.Kilograms > current && own.Contains(choice.Kilograms))
        ?? choices.FirstOrDefault(choice => choice.Kilograms > current)
        ?? choices[^1];

    private string WarningOf(Exercise exercise, double target, GoalFormSource source)
    {
        var own = OwnWeights(exercise, source);
        if (own.Count == 0)
        {
            return localization["GoalEditor_NoWeights"];
        }

        return own[^1] < target ? localization.Format("Goal_MissingWeight", texts.Weight(own[^1], exercise.Load), texts.Weight(target, exercise.Load)) : string.Empty;
    }

    private static List<double> OwnWeights(Exercise exercise, GoalFormSource source) =>
        source.Inventory.OptionsFor(exercise.Load).Select(option => option.Kilograms).ToList();

    private WeightChoice ToChoice(double kilograms, Exercise exercise) => new(kilograms, texts.Weight(kilograms, exercise.Load));
}
