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
    IWorkoutPlanner planner,
    IEquipmentService equipment,
    IPlanAnalyzer analyzer,
    IPlanGapService gaps,
    IWorkoutTimeEstimator estimator,
    IDisplayTextService texts,
    ILocalizationService localization,
    TimeProvider time) : ICatalogPresenter
{
    private readonly PlanRows rows = new(planner, exercises, texts, localization);

    private const string OwnPlansKey = "own";
    private const string NoEquipmentKey = "none";
    private const string WeightsKey = "weights";
    private const string MissingKey = "missing";
    private const string NextArrow = " → ";

    public IReadOnlyList<FilterOption> ExerciseFilters() =>
        [new FilterOption(null, localization["Filter_All"]), new FilterOption(WeightsKey, localization["Filter_Weights"]), new FilterOption(NoEquipmentKey, localization["Filter_NoEquipment"]), .. Enum.GetValues<ExerciseCategory>().Select(c => new FilterOption(c.ToString(), texts.Category(c)))];

    public IReadOnlyList<ExerciseCard> Exercises(string? text, string? filterKey, IReadOnlyList<Muscle> muscles)
    {
        var found = Search(text, filterKey);
        if (muscles.Count == 0)
        {
            return found.Select(ToCard).ToList();
        }

        // First what is made for the muscles, then what trains them along the way.
        return found
            .Select(exercise => (Exercise: exercise, Main: exercise.PrimaryMuscles.Count(muscles.Contains), Help: exercise.SecondaryMuscles.Where(muscles.Contains).ToList()))
            .Where(match => match.Main + match.Help.Count > 0)
            .OrderByDescending(match => match.Main)
            .ThenByDescending(match => match.Help.Count)
            .Select(match => match.Main > 0 ? ToCard(match.Exercise) : WithHelp(ToCard(match.Exercise), match.Help))
            .ToList();
    }

    public IReadOnlyList<FilterOption> RegionFilters(bool hasMissing)
    {
        var options = new List<FilterOption> { new(null, localization["Filter_All"]) };
        if (hasMissing)
        {
            options.Add(new FilterOption(MissingKey, localization["Filter_Missing"]));
        }

        options.AddRange(Enum.GetValues<BodyRegion>().Select(region => new FilterOption(region.ToString(), texts.Region(region))));
        return options;
    }

    public IReadOnlyList<Muscle> MusclesOf(string? regionKey, IReadOnlyList<Muscle> missing) =>
        regionKey == MissingKey ? missing : Enum.TryParse<BodyRegion>(regionKey, out var region) ? region.Muscles() : [];

    public string MuscleFilterText(string? regionName, IReadOnlyList<Muscle> muscles, int count) =>
        muscles.Count == 0 ? string.Empty : localization.Format("Exercises_ForMuscles", regionName ?? texts.Muscles(muscles), count);

    public async Task<IReadOnlyList<Muscle>> MissingInPlanAsync() =>
        await plans.GetActiveAsync() is { IsCompleted: false } day ? (await gaps.FindAsync(day.Plan.Workouts)).Muscles : [];

    private IEnumerable<Exercise> Search(string? text, string? filterKey) =>
        exercises.Search(text, Enum.TryParse<ExerciseCategory>(filterKey, out var category) ? category : null)
            .Where(exercise => filterKey switch
            {
                WeightsKey => exercise.Load != LoadKind.None,
                NoEquipmentKey => exercise.Load == LoadKind.None && exercise.Needs.Count == 0,
                _ => true,
            });

    private ExerciseCard WithHelp(ExerciseCard card, IEnumerable<Muscle> muscles) =>
        card with { MuscleText = localization.Format("Exercises_Helps", card.MuscleText, texts.Muscles(muscles)) };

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
            .OrderByDescending(plan => plan.Id == active)
            .Select(plan => ToCard(plan, plan.Id == active)).ToList();
    }

    public async Task<PlanDetail?> PlanAsync(string id) => await plans.FindAsync(id) is { } plan ? await DescribeAsync(plan) : null;

    public async Task<PlanDetail> DescribeAsync(TrainingPlan plan)
    {
        var running = await plans.GetActiveAsync() is { } day && day.Plan.Id == plan.Id ? day : null;
        var isActive = running is not null;
        var state = await planner.LoadAsync();
        var next = state.Rested();
        var analysis = await analyzer.AnalyzeAsync(plan, next, running?.State.CompletedWorkouts ?? 0);
        var measured = plan.Workouts.SelectMany(workout => planner.TargetsOf(plan, workout, next)).Where(target => target.IsMeasured).DistinctBy(target => target.ExerciseId).Count();
        return new PlanDetail(
            ToCard(plan, isActive),
            plan.Workouts.Select((workout, index) => new PlanWorkoutCard(
                localization.Pick(workout.Name) ?? plan.Id,
                localization.Format("Plan_Rounds", workout.Rounds, estimator.MinutesOf(planner.Build(plan, workout, next), next.Records)),
                rows.Of(plan, workout, next, running?.State).Select(WithLabels).ToList(),
                planner.Build(plan, workout, state),
                running is { IsCompleted: false } && index == running.State.CompletedWorkouts % plan.Workouts.Count)).ToList(),
            running is null ? null : new PlanStateCard(
                running.IsCompleted ? localization["Plan_Completed"] : localization.Format("Plan_Week", running.Week, plan.Weeks),
                localization.Format("Plan_WorkoutsDone", Math.Min(running.State.CompletedWorkouts, running.Total), running.Total),
                Math.Clamp(running.State.CompletedWorkouts / (double)running.Total, 0, 1),
                running.IsCompleted ? string.Empty : localization.Format("Plan_NextWorkout", localization.Pick(running.Next.Name) ?? plan.Id)),
            measured > 0 ? localization.Format("Plan_Measured", measured) : string.Empty,
            TurnsText(plan.Workouts.Select(workout => localization.Pick(workout.Name) ?? plan.Id).ToList()),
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

    /// <summary>Before the first workout there is only a start. After it, both start and today count.</summary>
    private PlanExerciseRow WithLabels(PlanExerciseRow row) => row.StartText.Length == 0
        ? row with { NowText = localization.Format("Plan_Start", row.NowText) }
        : row with { StartText = localization.Format("Plan_Start", row.StartText), NowText = localization.Format("Plan_Now", row.NowText) };

    private List<FactRow> FactsOf(TrainingPlan plan, PlanAnalysis analysis, bool isActive)
    {
        // One line per workout. A range like "37 to 42 minutes" looks as if it was the time for all of them.
        var facts = new List<FactRow>
        {
            Row("Workout", plan.Workouts.Count == 1
                ? localization.Format("Plan_Minutes", MinutesOf(analysis.WorkoutSeconds[0]))
                : string.Join('\n', plan.Workouts.Zip(analysis.WorkoutSeconds, (workout, seconds) => localization.Format("PlanFact_NamedMinutes", localization.Pick(workout.Name) ?? plan.Id, MinutesOf(seconds))))),
            Row("Week", localization.Format("PlanFact_WeekText", plan.DaysPerWeek, MinutesOf(analysis.WorkoutSeconds.Average() * plan.DaysPerWeek))),
        };
        facts.Add(Row("Total", localization.Format("PlanFact_TotalText", analysis.Workouts, plan.Weeks, Math.Max(1, Math.Round(analysis.TotalSeconds / 3600)))));
        if (analysis.DaysLeft > 0)
        {
            var end = time.Today().AddDays(analysis.DaysLeft).ToString("d", localization.Culture);
            facts.Add(Row("End", localization.Format(isActive ? "PlanFact_EndActive" : "PlanFact_EndNew", end)));
        }

        facts.Add(Row("Content", localization.Format("PlanFact_ContentText", analysis.Exercises, Math.Round(analysis.SetsPerWeek))));
        facts.Add(Row("Increase", localization[plan.IsAdaptive() ? "PlanFact_IncreaseText" : "PlanFact_IncreaseNone"]));
        facts.Add(Row("Strength", localization.Format("PlanFact_StrengthText", analysis.StrengthDays.ToString("0.#", localization.Culture), WhoGuideline.StrengthDays)));
        if (analysis.EnduranceMinutes >= 1)
        {
            facts.Add(Row("Endurance", localization.Format("PlanFact_EnduranceText", Math.Round(analysis.EnduranceMinutes), WhoGuideline.EnduranceMinutes)));
        }

        facts.Add(Row("Energy", analysis.EnergyKcal is { } energy
            ? localization.Format("PlanFact_EnergyText", Math.Max(10, Math.Round(energy / 10) * 10))
            : localization["Progress_EnergyMissing"]));
        return facts;
    }

    public string TurnsText(IReadOnlyList<string> workouts) =>
        workouts.Count < 2 ? string.Empty : localization.Format("Plan_Turns", string.Join(NextArrow, workouts.Append(workouts[0])));

    private FactRow Row(string key, string text) => new(localization[$"PlanFact_{key}"], text);

    private static int MinutesOf(double seconds) => Math.Max(1, (int)Math.Round(seconds / 60));

    public IReadOnlyList<SourceCard> Sources() => exercises.AllSources.Select(ToCard).ToList();

    public SourceCard Source(string id) => ToCard(exercises.AllSources.First(source => source.Id == id));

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
