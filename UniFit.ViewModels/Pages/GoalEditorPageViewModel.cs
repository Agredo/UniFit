using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class GoalEditorPageViewModel : PageViewModel
{
    private readonly ICatalogPresenter catalog;
    private readonly IGoalService goals;
    private readonly IDisplayTextService texts;
    private readonly INavigationService navigation;
    private readonly ITutorialEngine tutorial;

    public GoalEditorPageViewModel(ICatalogPresenter catalog, IGoalService goals, IDisplayTextService texts, INavigationService navigation, ITutorialEngine tutorial)
    {
        this.catalog = catalog;
        this.goals = goals;
        this.texts = texts;
        this.navigation = navigation;
        this.tutorial = tutorial;

        Exercises = catalog.GoalCandidates();
        var requested = navigation.GetId();
        SelectedExercise = Exercises.FirstOrDefault(exercise => exercise.Id == requested) ?? Exercises[0];
    }

    public IReadOnlyList<ExerciseCard> Exercises { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private ExerciseCard? selectedExercise;

    [ObservableProperty]
    private int target = 50;

    [ObservableProperty]
    private int currentMax = 10;

    [ObservableProperty]
    private bool isFast;

    [ObservableProperty]
    private bool isDistributed;

    [ObservableProperty]
    private string targetText = string.Empty;

    [ObservableProperty]
    private string currentMaxText = string.Empty;

    [ObservableProperty]
    private string forecastText = string.Empty;

    private GoalPace Pace => IsFast ? GoalPace.Fast : GoalPace.Reliable;

    private GoalStyle Style => IsDistributed ? GoalStyle.Distributed : GoalStyle.SingleSet;

    partial void OnSelectedExerciseChanged(ExerciseCard? value) => Refresh();

    partial void OnTargetChanged(int value) => Refresh();

    partial void OnCurrentMaxChanged(int value) => Refresh();

    partial void OnIsFastChanged(bool value) => Refresh();

    partial void OnIsDistributedChanged(bool value) => Refresh();

    [RelayCommand]
    private void ChooseReliable() => IsFast = false;

    [RelayCommand]
    private void ChooseFast() => IsFast = true;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        await goals.CreateAsync(SelectedExercise!.Id, Target, CurrentMax, Pace, Style);
        tutorial.Report(GuidanceEvents.GoalAdded);
        await navigation.NavigateBack();
    }

    private bool CanSave() => SelectedExercise is not null;

    private void Refresh()
    {
        if (SelectedExercise is not { } exercise)
        {
            return;
        }

        MeasureUnit unit = catalog.UnitOf(exercise.Id);
        TargetText = texts.Amount(Target, unit);
        CurrentMaxText = texts.Amount(CurrentMax, unit);
        ForecastText = texts.Forecast(goals.Preview(exercise.Id, Target, CurrentMax, Pace, Style));
    }
}
