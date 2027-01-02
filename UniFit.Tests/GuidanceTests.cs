using AgredoApplication.Onboarding;
using AgredoApplication.Tutorial;
using AgredoApplication.WhatsNew;
using UniFit.Data.Content;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Profile;
using UniFit.Services.Reminders;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class GuidanceTests
{
    private static readonly HashSet<EquipmentType> Bare = [];

    private readonly ContentCatalog content = new();
    private readonly MemoryRepository repository = new();
    private readonly FakeTime time = new();
    private readonly LocalizationService localization = new(new FakeSettings());
    private readonly OnboardingService onboarding = new(new MemoryOnboardingStore());
    private readonly FakeReminders reminders = new();
    private readonly PlanService plans;
    private readonly EquipmentService equipment;
    private readonly ProfileService profiles;
    private readonly WorkoutLogService log;
    private readonly TutorialEngine tutorial;
    private readonly WelcomeFlow flow;
    private readonly Player player;
    private readonly WelcomeService welcome;
    private readonly WhatsNewService whatsNew = new("1.0", () => new ReleaseNotes(new Release("1.0", new Change(ChangeKind.Feature, "Something"))), new MemoryWhatsNewStore());

    public GuidanceTests()
    {
        var exercises = new ExerciseService(content, localization);
        plans = new PlanService(content, repository, time);
        equipment = new EquipmentService(repository);
        profiles = new ProfileService(repository, time);
        log = new WorkoutLogService(repository, time);
        tutorial = new TutorialEngine(UniFitTutorials.Create(localization), new MemoryTutorialStore(), time);
        flow = new WelcomeFlow(new StarterPlans(content), reminders, localization);
        player = new Player(onboarding);
        welcome = new WelcomeService(flow, player, onboarding, tutorial, whatsNew, plans, new GoalService(repository, new ProgressionService(exercises), new WeightProgressionService(exercises), log, equipment, exercises, time), log, profiles, equipment);
    }

    [Fact]
    public void Suggested_plans_never_need_something_that_is_missing()
    {
        var starter = new StarterPlans(content);
        var exercises = content.Exercises.ToDictionary(exercise => exercise.Id);
        foreach (var category in Enum.GetValues<PlanCategory>())
        {
            foreach (var level in new[] { 1, 2, 3 })
            {
                var suggested = starter.Suggest([category], level, 3, Bare);
                Assert.True(suggested.Count > 0, $"{category} {level}");
                Assert.All(suggested.SelectMany(plan => plan.Workouts).SelectMany(workout => workout.Items), item =>
                {
                    Assert.Equal(LoadKind.None, exercises[item.ExerciseId].Load);
                    Assert.Empty(exercises[item.ExerciseId].Needs);
                });
            }
        }

        Assert.Equal("dumbbell-start", starter.Suggest([PlanCategory.Strength], 2, 3, new HashSet<EquipmentType> { EquipmentType.Dumbbell })[0].Id);
        Assert.Equal("kettlebell-compact", starter.Suggest([PlanCategory.Strength], 2, 3, new HashSet<EquipmentType> { EquipmentType.Kettlebell })[0].Id);
    }

    [Fact]
    public async Task The_answers_set_up_the_app()
    {
        player.Choose(WelcomeFlow.FocusStep, "strength");
        player.Choose(WelcomeFlow.LevelStep, "2");
        player.Choose(WelcomeFlow.EquipmentStep, nameof(EquipmentType.Dumbbell), nameof(EquipmentType.PullUpBar));
        player.Choose(WelcomeFlow.DaysStep, "4");
        player.Choose(WelcomeFlow.PlanStep, "dumbbell-start");
        await welcome.ShowIfDueAsync();

        Assert.Equal("dumbbell-start", (await plans.GetActiveAsync())!.Plan.Id);
        Assert.Equal(4, (await profiles.GetAsync()).WeeklyTarget);
        Assert.True((await equipment.GetInventoryAsync()).Has(EquipmentType.PullUpBar));

        // The tour follows, and the first steps already know about the plan and the weights.
        tutorial.Look(new HashSet<string> { GuidanceTargets.Week });
        Assert.Equal(("week", 4), (tutorial.Active!.Hint.Id, tutorial.Active.Count));
        Assert.Equal((1, 4), (tutorial.GetChecklist(UniFitTutorials.FirstSteps)!.Done, tutorial.GetChecklist(UniFitTutorials.FirstSteps)!.Entries.Count));

        await welcome.ShowIfDueAsync();
        Assert.Equal(1, player.Shown);
    }

    [Fact]
    public async Task New_users_see_no_release_notes_but_everybody_else_does()
    {
        await log.AddAsync(new WorkoutRecord());
        await welcome.ShowIfDueAsync();
        Assert.NotEmpty(await whatsNew.GetUnseenAsync());

        // The page below can ask for them while the questions are still open.
        var fresh = new GuidanceTests();
        fresh.player.IsSkipping = true;
        fresh.player.WhileOpen = async () => Assert.Empty(await fresh.whatsNew.GetUnseenAsync());
        await fresh.welcome.ShowIfDueAsync();
        Assert.Equal(1, fresh.player.Shown);
        Assert.Empty(await fresh.whatsNew.GetUnseenAsync());
    }

    [Fact]
    public async Task Whoever_skips_gets_the_first_steps_but_no_tour()
    {
        player.IsSkipping = true;
        await welcome.ShowIfDueAsync();
        tutorial.Look(new HashSet<string> { GuidanceTargets.Week });
        Assert.Null(tutorial.Active);
        Assert.NotNull(tutorial.GetChecklist(UniFitTutorials.FirstSteps));
        Assert.Null(await plans.GetActiveAsync());
    }

    [Fact]
    public void The_first_workout_in_rounds_is_explained_once()
    {
        var page = new HashSet<string> { GuidanceTargets.Round };
        tutorial.Look(page);
        Assert.Null(tutorial.Active);

        tutorial.Report(GuidanceEvents.CircuitStarted);
        tutorial.Look(page);
        Assert.Equal(("rounds", 2), (tutorial.Active!.Hint.Id, tutorial.Active.Count));
        tutorial.Close();
        tutorial.Report(GuidanceEvents.SidesPlanned);
        tutorial.Report(GuidanceEvents.CircuitStarted);
        tutorial.Look(page);
        Assert.Null(tutorial.Active);
    }

    [Fact]
    public async Task People_who_already_train_are_left_alone()
    {
        await log.AddAsync(new WorkoutRecord());
        await welcome.ShowIfDueAsync();
        Assert.Equal(0, player.Shown);
        Assert.Null(tutorial.GetChecklist(UniFitTutorials.FirstSteps));

        // They can still open it from the settings.
        player.IsSkipping = true;
        await welcome.ShowAgainAsync();
        Assert.Equal(1, player.Shown);
    }

    [Fact]
    public async Task Everything_has_a_text_in_every_language()
    {
        foreach (var language in localization.SupportedLanguages)
        {
            localization.SetLanguage(language);
            var answers = new OnboardingAnswers();
            answers.Set(WelcomeFlow.FocusStep, "strength");
            var texts = flow.Flow.Steps.SelectMany(step => new[] { step.Title.Value, step.Text.Value })
                .Concat(flow.Flow.Steps.OfType<ChoiceStep>().SelectMany(step => step.OptionsFor(answers)).SelectMany(option => new[] { option.Title.Value, option.Text.Value }))
                .Concat(flow.Flow.Steps.OfType<ActionStep>().SelectMany(step => new[] { step.ActionText.Value, step.SucceededText.Value, step.FailedText.Value }));
            var tutorials = UniFitTutorials.Create(localization);
            var hints = tutorials.Tours.SelectMany(tour => tour.Steps).Cast<Hint>().Concat(tutorials.Tips).SelectMany(hint => new[] { hint.Title.Value, hint.Text.Value });
            var steps = tutorials.Checklists.SelectMany(list => list.Items.Select(item => item.Title.Value).Append(list.Title.Value).Append(list.DoneText.Value));
            Assert.All(texts.Concat(hints).Concat(steps), text => Assert.DoesNotContain('_', text));
        }

        // Only the visuals the figure knows.
        Assert.All(flow.Flow.Steps.Select(step => step.Visual).OfType<string>(), visual => Assert.NotNull(content.Find(visual)));
        await Task.CompletedTask;
    }

    /// <summary>Goes through the flow the way a user would.</summary>
    private sealed class Player(IOnboardingService service) : IOnboardingPresenter
    {
        private readonly Dictionary<string, string[]> choices = [];

        public int Shown { get; private set; }

        public bool IsSkipping { get; set; }

        public Func<Task>? WhileOpen { get; set; }

        public void Choose(string step, params string[] options) => choices[step] = options;

        public async Task<OnboardingResult> ShowAsync(OnboardingFlow flow, bool isRepeated = false)
        {
            Shown++;
            var session = await service.OpenAsync(flow, isRepeated);
            if (WhileOpen is not null)
            {
                await WhileOpen();
            }

            if (IsSkipping)
            {
                await session.SkipAllAsync();
            }

            while (!session.Completion.IsCompleted)
            {
                if (choices.TryGetValue(session.Current.Id, out var chosen))
                {
                    session.Answers.Set(session.Current.Id, chosen);
                }

                Assert.True(session.CanContinue, session.Current.Id);
                await session.NextAsync();
            }

            return await session.Completion;
        }

        public async Task<OnboardingResult?> ShowIfDueAsync(OnboardingFlow flow) => await service.IsDueAsync(flow) ? await ShowAsync(flow) : null;
    }

    private sealed class FakeReminders : IReminderService
    {
        public Task<IReadOnlyList<Reminder>> GetAllAsync() => Task.FromResult<IReadOnlyList<Reminder>>([]);
        public Task<Reminder?> AddAsync() => Task.FromResult<Reminder?>(null);
        public Task<bool> SaveAsync(Reminder reminder) => Task.FromResult(false);
        public Task DeleteAsync(Guid id) => Task.CompletedTask;
        public Task RefreshAsync() => Task.CompletedTask;
    }
}
