using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Plans;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Profile;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public sealed partial class FocusOption(PlanCategory category, string name) : ObservableObject
{
    public PlanCategory Category { get; } = category;
    public string Name { get; } = name;

    [ObservableProperty]
    private bool isSelected;
}

public sealed record LevelOption(int Level, string Name);

/// <summary>One of the user's goals and whether the new plan should work towards it.</summary>
public sealed partial class GoalOption(GoalCard card, bool isSelected) : ObservableObject
{
    public Guid Id => card.Id;
    public string ExerciseId => card.ExerciseId;
    public string Name => card.Name;
    public string Text => $"{card.TargetText} · {card.ProgressText}";

    [ObservableProperty]
    private bool isSelected = isSelected;
}

/// <summary>The questions behind a suggested plan.</summary>
public partial class NewPlanPageViewModel : PageViewModel
{
    private const int MaximumFocuses = 3;

    /// <summary>With less time per week and focus hardly anything moves forward. A rule of thumb.</summary>
    private const int UsefulMinutesPerFocus = 40;

    private readonly IPlanEditorService editor;
    private readonly IPlanService plans;
    private readonly IPlanSuggestionService suggestions;
    private readonly ITodayPresenter today;
    private readonly IProfileService profiles;
    private readonly IEquipmentPresenter equipment;
    private readonly INavigationService navigation;
    private readonly IDialogService dialogs;
    private readonly ILocalizationService localization;
    private readonly HashSet<Guid> knownGoals = [];
    private bool isLoaded;

    public NewPlanPageViewModel(
        IPlanEditorService editor,
        IPlanService plans,
        IPlanSuggestionService suggestions,
        ITodayPresenter today,
        IProfileService profiles,
        IDisplayTextService texts,
        IEquipmentPresenter equipment,
        INavigationService navigation,
        IDialogService dialogs,
        ILocalizationService localization)
    {
        this.editor = editor;
        this.plans = plans;
        this.suggestions = suggestions;
        this.today = today;
        this.profiles = profiles;
        this.equipment = equipment;
        this.navigation = navigation;
        this.dialogs = dialogs;
        this.localization = localization;
        FocusOptions = Enum.GetValues<PlanCategory>()
            .Select(category => new FocusOption(category, category == PlanCategory.Strength ? localization["Focus_Strength"] : texts.Category(category)))
            .ToList();
        LevelOptions = Enumerable.Range(1, 3).Select(level => new LevelOption(level, texts.Level(level))).ToList();
        selectedLevel = LevelOptions[0];
    }

    public IReadOnlyList<FocusOption> FocusOptions { get; }

    public IReadOnlyList<LevelOption> LevelOptions { get; }

    [ObservableProperty]
    private IReadOnlyList<GoalOption> goals = [];

    [ObservableProperty]
    private LevelOption selectedLevel;

    [ObservableProperty]
    private int daysPerWeek = 3;

    [ObservableProperty]
    private int minutes = 20;

    [ObservableProperty]
    private bool useWeights;

    [ObservableProperty]
    private bool hasWeights;

    /// <summary>A hint when there is little time for many focuses. Nothing is forbidden.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAdvice))]
    private string advice = string.Empty;

    public bool HasAdvice => Advice.Length > 0;

    public override async Task AppearingAsync()
    {
        if (!isLoaded)
        {
            isLoaded = true;
            HasWeights = (await equipment.GetAsync()).Loads.Count > 0;
            UseWeights = HasWeights;
            DaysPerWeek = Math.Clamp((await profiles.GetAsync()).WeeklyTarget, 1, 7);
            if (await plans.GetActiveAsync() is { } active)
            {
                // Probably the next plan after this one.
                DaysPerWeek = active.Plan.DaysPerWeek;
                SelectedLevel = LevelOptions[Math.Clamp(active.Plan.Level, 1, 3) - 1];
                FocusOptions.First(option => option.Category == active.Plan.Category).IsSelected = true;
            }
        }

        // A goal that was just added is meant for this plan. The others keep their switch.
        var off = Goals.Where(goal => !goal.IsSelected).Select(goal => goal.Id).ToHashSet();
        Goals = (await today.GetGoalCardsAsync()).Select(card => new GoalOption(card, knownGoals.Add(card.Id) ? !card.IsReached : !off.Contains(card.Id))).ToList();
        ShowAdvice();
    }

    partial void OnDaysPerWeekChanged(int value) => ShowAdvice();

    partial void OnMinutesChanged(int value) => ShowAdvice();

    [RelayCommand]
    private async Task ToggleFocusAsync(FocusOption option)
    {
        if (!option.IsSelected && FocusOptions.Count(other => other.IsSelected) >= MaximumFocuses)
        {
            await TellAsync("NewPlan_TooManyTitle", localization.Format("NewPlan_TooMany", MaximumFocuses));
            return;
        }

        option.IsSelected = !option.IsSelected;
        ShowAdvice();
    }

    [RelayCommand]
    private Task AddGoalAsync() => navigation.GoToAsync(Routes.GoalEditor);

    [RelayCommand]
    private Task EditGoalAsync(GoalOption option) => navigation.GoToAsync(Routes.GoalEditor, option.Id.ToString());

    [RelayCommand]
    private async Task SuggestAsync()
    {
        var goalIds = Goals.Where(goal => goal.IsSelected).Select(goal => goal.ExerciseId).Distinct().ToList();
        var focuses = FocusOptions.Where(option => option.IsSelected).Select(option => option.Category).ToList();
        if (focuses.Count == 0)
        {
            focuses = [.. suggestions.FocusesOf(goalIds)];
        }

        if (focuses.Count == 0)
        {
            await TellAsync("NewPlan_NothingTitle", localization["NewPlan_Nothing"]);
            return;
        }

        await editor.StartFromSuggestionAsync(new PlanWish(focuses[0], SelectedLevel.Level, DaysPerWeek, Minutes, UseWeights)
        {
            MoreFocuses = focuses.Skip(1).ToList(),
            GoalExerciseIds = goalIds,
        });
        await navigation.GoToAsync(Routes.PlanDetail, Routes.DraftId);
    }

    private void ShowAdvice()
    {
        var count = FocusOptions.Count(option => option.IsSelected);
        Advice = count > 1 && DaysPerWeek * Minutes < count * UsefulMinutesPerFocus
            ? localization.Format("NewPlan_Advice", DaysPerWeek, Minutes, count)
            : string.Empty;
    }

    private Task TellAsync(string title, string text) => dialogs.AlertAsync(localization[title], text, localization["Common_Close"]);
}
