using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class CatalogPresenter(
    IExerciseService exercises,
    IPlanService plans,
    IWorkoutFactory workouts,
    IEquipmentService equipment,
    IDisplayTextService texts,
    ILocalizationService localization) : ICatalogPresenter
{
    private const string OwnPlansKey = "own";
    private const string NoEquipmentKey = "none";
    private const string WeightsKey = "weights";

    public IReadOnlyList<FilterOption> ExerciseFilters() =>
        [new FilterOption(null, localization["Filter_All"]), new FilterOption(WeightsKey, localization["Filter_Weights"]), new FilterOption(NoEquipmentKey, localization["Filter_NoEquipment"]), .. Enum.GetValues<ExerciseCategory>().Select(c => new FilterOption(c.ToString(), texts.Category(c)))];

    public IReadOnlyList<ExerciseCard> Exercises(string? text, string? filterKey) =>
        exercises.Search(text, Enum.TryParse<ExerciseCategory>(filterKey, out var category) ? category : null)
            .Where(exercise => filterKey switch
            {
                WeightsKey => exercise.Load != LoadKind.None,
                NoEquipmentKey => exercise.Load == LoadKind.None && exercise.Needs.Count == 0,
                _ => true,
            })
            .Select(ToCard).ToList();

    public IReadOnlyList<ExerciseCard> GoalCandidates() => exercises.GoalCandidates.Select(ToCard).ToList();

    public MeasureUnit UnitOf(string exerciseId) => exercises.Get(exerciseId).Measure;

    public ExerciseDetail Exercise(string id)
    {
        var exercise = exercises.Get(id);
        return new ExerciseDetail(
            ToCard(exercise),
            localization.Pick(exercise.Summary) ?? string.Empty,
            (localization.Pick(exercise.Steps) ?? []).Select((step, index) => new NumberedText((index + 1).ToString(localization.Culture), step)).ToList(),
            localization.Pick(exercise.Mistake) ?? string.Empty,
            texts.Muscles(exercise.PrimaryMuscles),
            texts.Muscles(exercise.SecondaryMuscles),
            exercise.Rating.Strength,
            exercise.Rating.Cardio,
            exercise.Rating.Mobility,
            exercise.Easier is { } easier ? ToCard(exercises.Get(easier)) : null,
            exercise.Harder is { } harder ? ToCard(exercises.Get(harder)) : null,
            exercises.SourcesOf(exercise).Select(ToCard).ToList(),
            NeedsText([exercise]),
            exercise.Load != LoadKind.None);
    }

    public async Task<bool> IsMissingEquipmentAsync(string exerciseId) =>
        !(await equipment.GetInventoryAsync()).CanDo(exercises.Get(exerciseId));

    public IReadOnlyList<FilterOption> PlanFilters() =>
        [new FilterOption(null, localization["Filter_All"]), new FilterOption(OwnPlansKey, localization["Filter_OwnPlans"]), .. Enum.GetValues<PlanCategory>().Select(c => new FilterOption(c.ToString(), texts.Category(c)))];

    public async Task<IReadOnlyList<PlanCard>> PlansAsync(string? filterKey)
    {
        var active = (await plans.GetActiveAsync())?.Plan.Id;
        PlanCategory? category = Enum.TryParse<PlanCategory>(filterKey, out var parsed) ? parsed : null;
        return (await plans.GetPlansAsync())
            .Where(plan => filterKey == OwnPlansKey ? plans.IsUserPlan(plan.Id) : category is null || plan.Category == category)
            .Select(plan => ToCard(plan, plan.Id == active)).ToList();
    }

    public async Task<PlanDetail?> PlanAsync(string id)
    {
        if (await plans.FindAsync(id) is not { } plan)
        {
            return null;
        }

        var active = await plans.GetActiveAsync();
        var isActive = active?.Plan.Id == id;
        var week = isActive ? active!.Week - 1 : 0;
        return new PlanDetail(
            ToCard(plan, isActive),
            plan.Workouts.Select(workout => ToCard(plan, workout, week)).ToList(),
            !ExercisesOf(plan).All((await equipment.GetInventoryAsync()).CanDo));
    }

    public IReadOnlyList<SourceCard> Sources() => exercises.AllSources.Select(ToCard).ToList();

    private PlanWorkoutCard ToCard(TrainingPlan plan, PlanWorkout planWorkout, int week)
    {
        var workout = workouts.FromPlan(plan, planWorkout, week);
        var rows = workout.Steps
            .Where(step => step.SetNumber == 1 && step.Side != 2)
            .Select(step => new PlanExerciseRow(
                step.ExerciseId,
                exercises.NameOf(step.ExerciseId),
                step.Side == 0 ? texts.Amount(step.Amount, step.Unit) : localization.Format("Unit_PerSide", texts.Amount(step.Amount, step.Unit))))
            .ToList();
        return new PlanWorkoutCard(
            workout.Title,
            localization.Format("Plan_Rounds", planWorkout.Rounds, plans.EstimateMinutes(workout)),
            rows,
            workout);
    }

    private PlanCard ToCard(TrainingPlan plan, bool isActive) => new(
        plan.Id,
        localization.Pick(plan.Name) ?? plan.Id,
        localization.Pick(plan.Summary) ?? string.Empty,
        texts.Category(plan.Category),
        localization.Format("Plan_Facts", texts.Level(plan.Level), plan.Weeks, plan.DaysPerWeek),
        plan.Workouts[0].Items[0].ExerciseId,
        isActive,
        plans.IsUserPlan(plan.Id),
        NeedsText(ExercisesOf(plan)));

    private IReadOnlyList<Exercise> ExercisesOf(TrainingPlan plan) =>
        plan.Workouts.SelectMany(workout => workout.Items).Select(item => exercises.Get(item.ExerciseId)).Distinct().ToList();

    private string NeedsText(IReadOnlyList<Exercise> used) =>
        texts.Needs(used) is { Length: > 0 } needs ? localization.Format("Equipment_Needs", needs) : string.Empty;

    private ExerciseCard ToCard(Exercise exercise) => new(
        exercise.Id,
        localization.Pick(exercise.Name) ?? exercise.Id,
        texts.Category(exercise.Category),
        texts.Level(exercise.Level),
        texts.Muscles(exercise.PrimaryMuscles.Count > 0 ? exercise.PrimaryMuscles : exercise.SecondaryMuscles),
        exercise.PrimaryMuscles,
        exercise.SecondaryMuscles);

    private SourceCard ToCard(EvidenceSource source) =>
        new(source.Title, $"{source.Authors}, {source.Year}", localization.Pick(source.Finding) ?? string.Empty, source.Url);
}
