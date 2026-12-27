using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Goals;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class GoalEditorPageViewModel : PageViewModel
{
    private readonly IGoalFormPresenter presenter;
    private readonly IGoalService goals;
    private readonly INavigationService navigation;
    private readonly ITutorialEngine tutorial;
    private GoalFormSource source = GoalFormSource.Empty;
    private bool isLoaded;
    private bool isFilling;

    public GoalEditorPageViewModel(ICatalogPresenter catalog, IGoalFormPresenter presenter, IGoalService goals, INavigationService navigation, ITutorialEngine tutorial)
    {
        this.presenter = presenter;
        this.goals = goals;
        this.navigation = navigation;
        this.tutorial = tutorial;

        Exercises = catalog.GoalCandidates();
        var requested = navigation.GetId();
        selectedExercise = Exercises.FirstOrDefault(exercise => exercise.Id == requested) ?? Exercises[0];
        form = presenter.Describe(selectedExercise.Id, source);
        preview = presenter.Preview(Draft(selectedExercise), source);
        Fill(form);
    }

    public IReadOnlyList<ExerciseCard> Exercises { get; }

    [ObservableProperty]
    private ExerciseCard? selectedExercise;

    [ObservableProperty]
    private GoalForm form;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private GoalPreview preview;

    [ObservableProperty]
    private int target;

    [ObservableProperty]
    private int currentMax;

    [ObservableProperty]
    private IReadOnlyList<WeightChoice> targetWeights = [];

    [ObservableProperty]
    private IReadOnlyList<WeightChoice> currentWeights = [];

    [ObservableProperty]
    private WeightChoice? targetWeight;

    [ObservableProperty]
    private WeightChoice? currentWeight;

    [ObservableProperty]
    private bool isFast;

    [ObservableProperty]
    private bool isDistributed;

    public override async Task AppearingAsync()
    {
        source = await presenter.LoadAsync();
        if (SelectedExercise is not { } exercise)
        {
            return;
        }

        // Coming back to the page must not throw away what was already entered.
        var fresh = presenter.Describe(exercise.Id, source);
        Fill(isLoaded
            ? fresh with
            {
                Target = Target,
                CurrentMax = CurrentMax,
                TargetWeight = fresh.TargetWeights.FirstOrDefault(choice => choice.Kilograms == TargetWeight?.Kilograms) ?? fresh.TargetWeight,
                CurrentWeight = fresh.CurrentWeights.FirstOrDefault(choice => choice.Kilograms == CurrentWeight?.Kilograms) ?? fresh.CurrentWeight,
            }
            : fresh);
        isLoaded = true;
    }

    partial void OnSelectedExerciseChanged(ExerciseCard? value)
    {
        if (value is null)
        {
            return;
        }

        // Between two exercises without a weight the numbers stay as they are.
        var next = presenter.Describe(value.Id, source);
        Fill(next.HasWeight || Form.HasWeight ? next : next with { Target = Target, CurrentMax = CurrentMax });
    }

    partial void OnTargetChanged(int value) => Refresh();

    partial void OnCurrentMaxChanged(int value) => Refresh();

    partial void OnTargetWeightChanged(WeightChoice? value) => Refresh();

    partial void OnCurrentWeightChanged(WeightChoice? value) => Refresh();

    partial void OnIsFastChanged(bool value) => Refresh();

    partial void OnIsDistributedChanged(bool value) => Refresh();

    [RelayCommand]
    private void ChooseReliable() => IsFast = false;

    [RelayCommand]
    private void ChooseFast() => IsFast = true;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        await goals.CreateAsync(Draft(SelectedExercise!));
        tutorial.Report(GuidanceEvents.GoalAdded);
        await navigation.NavigateBack();
    }

    private bool CanSave() => SelectedExercise is not null && Preview.IsComplete;

    private void Fill(GoalForm next)
    {
        isFilling = true;
        Form = next;
        Target = next.Target;
        CurrentMax = next.CurrentMax;

        // A picker keeps its old position when only the list changes, so the selection goes first.
        TargetWeight = null;
        CurrentWeight = null;
        TargetWeights = next.TargetWeights;
        CurrentWeights = next.CurrentWeights;
        TargetWeight = next.TargetWeight;
        CurrentWeight = next.CurrentWeight;
        isFilling = false;
        Refresh();
    }

    private void Refresh()
    {
        if (!isFilling && SelectedExercise is { } exercise)
        {
            Preview = presenter.Preview(Draft(exercise), source);
        }
    }

    private GoalDraft Draft(ExerciseCard exercise) => new(
        exercise.Id,
        Math.Max(1, Target),
        CurrentMax,
        IsFast ? GoalPace.Fast : GoalPace.Reliable,
        IsDistributed ? GoalStyle.Distributed : GoalStyle.SingleSet,
        TargetWeight?.Kilograms,
        CurrentWeight?.Kilograms);
}
