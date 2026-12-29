using AgredoApplication.Onboarding;
using UniFit.Models.Equipment;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Services.Localization;
using UniFit.Services.Reminders;

namespace UniFit.Services.Guidance;

/// <summary>The questions of the first start and how to read the answers.</summary>
public sealed class WelcomeFlow
{
    public const string FocusStep = "focus";
    public const string LevelStep = "level";
    public const string EquipmentStep = "equipment";
    public const string DaysStep = "days";
    public const string PlanStep = "plan";
    public const string ReminderStep = "reminder";

    /// <summary>The option of <see cref="PlanStep"/> for people who want to look around first.</summary>
    public const string NoPlan = "none";

    private const string Strength = "strength";
    private const int FewestPlans = 3;
    private const int FewestDays = 2;
    private const int MostDays = 6;

    private static readonly Dictionary<string, PlanCategory[]> Focuses = new()
    {
        [Strength] = [PlanCategory.Strength],
        ["core"] = [PlanCategory.Core],
        ["legs"] = [PlanCategory.Legs],
        ["cardio"] = [PlanCategory.Cardio],
        ["calm"] = [PlanCategory.Yoga, PlanCategory.Pilates, PlanCategory.Mobility],
    };

    private static readonly EquipmentType[] Offered =
        [EquipmentType.Dumbbell, EquipmentType.Kettlebell, EquipmentType.Barbell, EquipmentType.Bench, EquipmentType.PullUpBar];

    private readonly IStarterPlans plans;
    private readonly ILocalizationService localization;

    public WelcomeFlow(IStarterPlans plans, IReminderService reminders, ILocalizationService localization)
    {
        this.plans = plans;
        this.localization = localization;
        Flow = new OnboardingFlow(
            "welcome",
            new InfoStep("hello") { Visual = "jumping-jack", Title = Text("Welcome_HelloTitle"), Text = Text("Welcome_HelloText") },
            new ChoiceStep(FocusStep, Focuses.Keys.Select(key => new ChoiceOption(key, Text($"Welcome_Focus_{key}"))).ToList())
            {
                Title = Text("Welcome_FocusTitle"),
                Text = Text("Welcome_FocusText"),
                IsMultiple = true,
            },
            new ChoiceStep(LevelStep, Enumerable.Range(1, 3).Select(level => new ChoiceOption(level.ToString(), Text($"Welcome_Level{level}"), Text($"Welcome_Level{level}Text"))).ToList())
            {
                Title = Text("Welcome_LevelTitle"),
            },
            new ChoiceStep(EquipmentStep, Offered.Select(type => new ChoiceOption(type.ToString(), Text($"Welcome_Equipment_{type}"))).ToList())
            {
                Title = Text("Welcome_EquipmentTitle"),
                Text = Text("Welcome_EquipmentText"),
                IsMultiple = true,
                Minimum = 0,
                ShowWhen = answers => answers.IsChosen(FocusStep, Strength),
            },
            new NumberStep(DaysStep, FewestDays, MostDays, UserProfile.DefaultWeeklyTarget)
            {
                Title = Text("Welcome_DaysTitle"),
                Text = Text("Welcome_DaysText"),
                Format = days => localization.Format("Welcome_Days", days),
            },
            new ChoiceStep(PlanStep, PlanOptions) { Title = Text("Welcome_PlanTitle"), Text = Text("Welcome_PlanText") },
            new ActionStep(ReminderStep, async _ => (await reminders.GetAllAsync()).Count > 0 || await reminders.AddAsync() is not null)
            {
                Title = Text("Welcome_ReminderTitle"),
                Text = Text("Welcome_ReminderText"),
                ActionText = Text("Welcome_ReminderAction"),
                SucceededText = Text("Welcome_ReminderDone"),
                FailedText = Text("Welcome_ReminderFailed"),
            },
            new InfoStep("ready") { Visual = "plank", Title = Text("Welcome_ReadyTitle"), Text = Text("Welcome_ReadyText") });
    }

    public OnboardingFlow Flow { get; }

    /// <summary>What was chosen, or null when the question did not come up.</summary>
    public static IReadOnlySet<EquipmentType>? EquipmentOf(OnboardingAnswers answers) =>
        answers.Has(EquipmentStep) ? Read(answers) : null;

    private static HashSet<EquipmentType> Read(OnboardingAnswers answers)
    {
        var chosen = answers.All(EquipmentStep).Select(Enum.Parse<EquipmentType>).ToHashSet();
        if (chosen.Contains(EquipmentType.Barbell))
        {
            chosen.Add(EquipmentType.Rack); // The option asks for both.
        }

        return chosen;
    }

    private IReadOnlyList<ChoiceOption> PlanOptions(OnboardingAnswers answers)
    {
        var focuses = answers.All(FocusStep).DefaultIfEmpty(Strength).ToList();
        var equipment = focuses.Contains(Strength) ? Read(answers) : [];
        var level = answers.GetNumber(LevelStep) ?? 1;
        var days = answers.GetNumber(DaysStep) ?? UserProfile.DefaultWeeklyTarget;

        // In turns, so that every wish is represented.
        return focuses
            .SelectMany(focus => plans.Suggest(Focuses[focus], level, days, equipment).Select((plan, rank) => (Plan: plan, Rank: rank)))
            .OrderBy(suggestion => suggestion.Rank)
            .Select(suggestion => suggestion.Plan)
            .Take(Math.Max(FewestPlans, focuses.Count))
            .Select(plan => new ChoiceOption(
                plan.Id,
                new StepText(() => localization.Pick(plan.Name) ?? plan.Id),
                new StepText(() => localization.Format("Welcome_PlanLength", plan.Weeks, plan.DaysPerWeek) + " " + localization.Pick(plan.Summary))))
            .Append(new ChoiceOption(NoPlan, Text("Welcome_NoPlan"), Text("Welcome_NoPlanText")))
            .ToList();
    }

    private StepText Text(string key) => new(() => localization[key]);
}
