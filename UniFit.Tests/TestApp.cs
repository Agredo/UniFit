using UniFit.Data.Content;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Gamification;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Profile;
using UniFit.Services.Reminders;
using UniFit.Services.Statistics;
using UniFit.Services.Training;

namespace UniFit.Tests;

/// <summary>The services of the app the way they work together, with everything in memory.</summary>
internal sealed class TestApp
{
    public TestApp()
    {
        Localization = new LocalizationService(new FakeSettings());
        Texts = new DisplayTextService(Localization);
        Exercises = new ExerciseService(Content, Localization);
        Equipment = new EquipmentService(Repository);
        Profiles = new ProfileService(Repository, Time);
        Log = new WorkoutLogService(Repository, Time);
        Workouts = new WorkoutFactory(Exercises, Localization);
        Plans = new PlanService(Content, Repository, Time);
        var (progression, weightProgression) = (new ProgressionService(Exercises), new WeightProgressionService(Exercises));
        Goals = new GoalService(Repository, progression, weightProgression, Log, Equipment, Exercises, Time);
        Planner = new WorkoutPlanner(Repository, Log, Equipment, Exercises, progression, weightProgression, Workouts, Time);
        Estimator = new WorkoutTimeEstimator(Content);
        Suggestions = new PlanSuggestionService(Content, Workouts, Estimator, Texts, Localization);
        Editor = new PlanEditorService(Plans, Suggestions, Exercises, Equipment, Log, Localization);
        Gaps = new PlanGapService(Exercises, Equipment, Suggestions);
        Runner = new WorkoutRunner(new FakeTicker(), Time, new SilentCues());
        Starter = new WorkoutStarter(Runner, Workouts, Log, Equipment, Exercises);
        Analyzer = new PlanAnalyzer(Exercises, Planner, Estimator, Profiles);
        Catalog = new CatalogPresenter(Exercises, Plans, Planner, Equipment, Analyzer, Gaps, Estimator, Texts, Localization, Time);
        Statistics = new StatisticsService(Log, Exercises, Profiles, Time);
        var gamification = new GamificationService(Log, Profiles, Exercises, Time);
        Today = new TodayPresenter(Goals, Plans, Planner, Estimator, gamification, Exercises, Texts, Localization);
        GoalForm = new GoalFormPresenter(Goals, Exercises, Equipment, Log, Texts, Localization, Time);
        Completion = new WorkoutCompletionService(Log, Goals, Plans, new NoReminders(), Profiles, Statistics, Exercises, gamification, Estimator, new NoUniTracks(), Time);
    }

    public ContentCatalog Content { get; } = new();
    public MemoryRepository Repository { get; } = new();
    public FakeTime Time { get; } = new();
    public LocalizationService Localization { get; }
    public DisplayTextService Texts { get; }
    public ExerciseService Exercises { get; }
    public EquipmentService Equipment { get; }
    public ProfileService Profiles { get; }
    public WorkoutLogService Log { get; }
    public WorkoutFactory Workouts { get; }
    public PlanService Plans { get; }
    public GoalService Goals { get; }
    public WorkoutPlanner Planner { get; }
    public PlanSuggestionService Suggestions { get; }
    public PlanEditorService Editor { get; }
    public PlanGapService Gaps { get; }
    public WorkoutTimeEstimator Estimator { get; }
    public WorkoutRunner Runner { get; }
    public WorkoutStarter Starter { get; }
    public PlanAnalyzer Analyzer { get; }
    public CatalogPresenter Catalog { get; }
    public StatisticsService Statistics { get; }
    public TodayPresenter Today { get; }
    public GoalFormPresenter GoalForm { get; }
    public WorkoutCompletionService Completion { get; }

    public int DayNumber => DateOnly.FromDateTime(Time.Now.Date).DayNumber;

    public static PlanItem Item(string exerciseId, int amount = 10) => new() { ExerciseId = exerciseId, Amount = amount };

    /// <summary>One workout with three rounds.</summary>
    public static TrainingPlan Plan(params PlanItem[] items) => new()
    {
        Id = "test",
        Weeks = 6,
        DaysPerWeek = 3,
        WeeklyIncreasePercent = 5,
        Workouts = [new PlanWorkout { Rounds = 3, RestSeconds = 60, Items = [.. items] }],
    };

    public async Task OwnAsync(EquipmentType type, int count, params double[] weights)
    {
        foreach (var weight in weights)
        {
            await Equipment.AddAsync(type, weight, count);
        }
    }

    public async Task<IReadOnlyList<ExerciseTarget>> TargetsAsync(TrainingPlan plan) => Planner.TargetsOf(plan, plan.Workouts[0], await Planner.LoadAsync());

    /// <summary>Starts the first workout of the plan the way the page does.</summary>
    public async Task StartAsync(TrainingPlan plan)
    {
        await Starter.StartAsync(Planner.Build(plan, plan.Workouts[0], await Planner.LoadAsync()));
        Runner.Begin();
    }

    /// <summary>Goes through the running workout and saves it.</summary>
    /// <param name="effort">How it felt at the end.</param>
    /// <param name="perform">What the user does in a set. Null means exactly what was asked.</param>
    public async Task FinishAsync(Effort effort, Func<WorkoutStep, (int Amount, Effort? Feel)>? perform = null)
    {
        Runner.Begin();
        while (Runner.Phase != WorkoutPhase.Finished)
        {
            if (Runner.Phase == WorkoutPhase.Resting)
            {
                Runner.SkipRest();
                continue;
            }

            var step = Runner.Step!;
            var (amount, feel) = perform?.Invoke(step) ?? (step.Amount, null);
            Runner.CompleteSet(amount, feel);
        }

        await Completion.CompleteAsync(Runner, effort);
    }

    public void Pass(int days) => Time.Now = Time.Now.AddDays(days);
}
