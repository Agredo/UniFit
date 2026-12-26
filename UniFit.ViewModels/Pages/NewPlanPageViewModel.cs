using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Plans;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public sealed record FocusOption(PlanCategory Category, string Name);

public sealed record LevelOption(int Level, string Name);

/// <summary>Start of an own plan: a suggestion that fits, or an empty one.</summary>
public partial class NewPlanPageViewModel : PageViewModel
{
    private readonly IPlanEditorService editor;
    private readonly IEquipmentPresenter equipment;
    private readonly INavigationService navigation;

    public NewPlanPageViewModel(IPlanEditorService editor, IDisplayTextService texts, IEquipmentPresenter equipment, INavigationService navigation)
    {
        this.editor = editor;
        this.equipment = equipment;
        this.navigation = navigation;
        FocusOptions = Enum.GetValues<PlanCategory>().Select(category => new FocusOption(category, texts.Category(category))).ToList();
        LevelOptions = Enumerable.Range(1, 3).Select(level => new LevelOption(level, texts.Level(level))).ToList();
        selectedFocus = FocusOptions[0];
        selectedLevel = LevelOptions[0];
    }

    public IReadOnlyList<FocusOption> FocusOptions { get; }

    public IReadOnlyList<LevelOption> LevelOptions { get; }

    [ObservableProperty]
    private FocusOption selectedFocus;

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

    public override async Task AppearingAsync()
    {
        HasWeights = (await equipment.GetAsync()).Loads.Count > 0;
        UseWeights = HasWeights;
    }

    [RelayCommand]
    private async Task SuggestAsync()
    {
        await editor.StartFromSuggestionAsync(new PlanWish(SelectedFocus.Category, SelectedLevel.Level, DaysPerWeek, Minutes, UseWeights));
        await navigation.GoToAsync(Routes.PlanEditor);
    }

    [RelayCommand]
    private Task StartEmptyAsync()
    {
        editor.StartEmpty();
        return navigation.GoToAsync(Routes.PlanEditor);
    }
}
