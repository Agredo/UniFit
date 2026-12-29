using AgredoApplication.SportScience.Guidelines;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

public sealed class CatalogPresenter(
    IExerciseService exercises,
    IPlanService plans,
    IWorkoutFactory workouts,
    IEquipmentService equipment,
    IPlanAnalyzer analyzer,
    IDisplayTextService texts,
    ILocalizationService localization,
    TimeProvider time) : ICatalogPresenter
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

    public ExerciseDetail Exercise(string id)
    {
        var exercise = exercises.Get(id);
        return new ExerciseDetail(
            ToCard(exercise),
            texts.Muscles(exercise.PrimaryMuscles),
            texts.Muscles(exercise.SecondaryMuscles),
            exercise.Rating.Strength,
            exercise.Rating.Cardio,
            exercise.Rating.Mobility,
            exercise.Easier is { } easier ? ToCard(exercises.Get(easier)) : null,
            exercise.Harder is { } harder ? ToCard(exercises.Get(harder)) : null,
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
        var analysis = await analyzer.AnalyzeAsync(plan, active is { } running && isActive ? running.State.CompletedWorkouts : 0);
        return new PlanDetail(
            ToCard(plan, isActive),
            plan.Workouts.Select(workout => ToCard(plan, workout, week)).ToList(),
            !ExercisesOf(plan).All((await equipment.GetInventoryAsync()).CanDo),
            FactsOf(plan, analysis, isActive),
            analysis.Primary,
            analysis.Secondary,
            texts.Muscles(analysis.Primary),
            texts.Muscles(analysis.Secondary),
            analysis.Muscles.Select(volume => MuscleRow.Of(volume, texts, localization)).ToList(),
            analysis.Muscles.Count == 0
                ? string.Empty
                : localization.Format("PlanFact_Untrained", texts.Muscles(Enum.GetValues<Muscle>().Except(analysis.Primary).Except(analysis.Secondary))),
            analysis.Rating.Strength,
            analysis.Rating.Cardio,
            analysis.Rating.Mobility);
    }

    private List<FactRow> FactsOf(TrainingPlan plan, PlanAnalysis analysis, bool isActive)
    {
        var (shortest, longest) = (MinutesOf(analysis.ShortestSeconds), MinutesOf(analysis.LongestSeconds));
        var rows = new List<FactRow>
        {
            Row("Workout", shortest == longest ? localization.Format("Plan_Minutes", longest) : localization.Format("PlanFact_MinutesRange", shortest, longest)),
        };
        if (MinutesOf(analysis.LastWeekSeconds) > MinutesOf(analysis.FirstWeekSeconds))
        {
            rows.Add(Row("LastWeek", localization.Format("PlanFact_LastWeekText", MinutesOf(analysis.LastWeekSeconds))));
        }

        rows.Add(Row("Week", localization.Format("PlanFact_WeekText", plan.DaysPerWeek, MinutesOf(analysis.FirstWeekSeconds * plan.DaysPerWeek))));
        rows.Add(Row("Total", localization.Format("PlanFact_TotalText", analysis.Workouts, plan.Weeks, Math.Max(1, Math.Round(analysis.TotalSeconds / 3600)))));
        if (analysis.DaysLeft > 0)
        {
            var end = time.Today().AddDays(analysis.DaysLeft).ToString("d", localization.Culture);
            rows.Add(Row("End", localization.Format(isActive ? "PlanFact_EndActive" : "PlanFact_EndNew", end)));
        }

        rows.Add(Row("Content", localization.Format("PlanFact_ContentText", analysis.Exercises, Math.Round(analysis.SetsPerWeek))));
        rows.Add(Row("Increase", plan.WeeklyIncreasePercent > 0 ? localization.Format("PlanFact_IncreaseText", plan.WeeklyIncreasePercent) : localization["PlanFact_IncreaseNone"]));
        rows.Add(Row("Strength", localization.Format("PlanFact_StrengthText", analysis.StrengthDays.ToString("0.#", localization.Culture), WhoGuideline.StrengthDays)));
        if (analysis.EnduranceMinutes >= 1)
        {
            rows.Add(Row("Endurance", localization.Format("PlanFact_EnduranceText", Math.Round(analysis.EnduranceMinutes), WhoGuideline.EnduranceMinutes)));
        }

        rows.Add(Row("Energy", analysis.EnergyKcal is { } energy
            ? localization.Format("PlanFact_EnergyText", Math.Max(10, Math.Round(energy / 10) * 10))
            : localization["Progress_EnergyMissing"]));
        return rows;
    }

    private FactRow Row(string key, string text) => new(localization[$"PlanFact_{key}"], text);

    private static int MinutesOf(double seconds) => Math.Max(1, (int)Math.Round(seconds / 60));

    public IReadOnlyList<SourceCard> Sources() => exercises.AllSources.Select(ToCard).ToList();

    public SourceCard Source(string id) => ToCard(exercises.AllSources.First(source => source.Id == id));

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
        new(source.Id, source.Title, $"{source.Authors}, {source.Year}", localization.Pick(source.Finding) ?? string.Empty, source.Url);
}
