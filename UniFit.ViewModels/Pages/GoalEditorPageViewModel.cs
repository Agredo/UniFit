using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Goals;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

/// <summary>A new goal, or one that already exists when the page is opened with its id.</summary>
public partial class GoalEditorPageViewModel : PageViewModel
{
    private readonly IGoalFormPresenter presenter;
    private readonly IGoalService goals;
    private readonly IExercisePicker picker;
    private readonly INavigationService navigation;
    private readonly IReadOnlyList<ExerciseCard> exercises;
    private readonly Guid? goalId;
    private GoalFormSource source = GoalFormSource.Empty;
    private (int CurrentMax, double? Kilograms, bool IsUnknown) savedLevel;
    private bool isLoaded;
    private bool isFilling;

    public GoalEditorPageViewModel(
        ICatalogPresenter catalog,
        IGoalFormPresenter presenter,
        IGoalService goals,
        IExercisePicker picker,
        INavigationService navigation,
        ILocalizationService localization)
    {
        this.presenter = presenter;
        this.goals = goals;
        this.picker = picker;
        this.navigation = navigation;

        exercises = catalog.GoalCandidates();
        var requested = navigation.GetId();
        goalId = Guid.TryParse(requested, out var id) ? id : null;
        Title = localization[goalId is null ? "GoalEditor_Title" : "GoalEditor_EditTitle"];
        selectedExercise = exercises.FirstOrDefault(exercise => exercise.Id == requested) ?? exercises[0];
        form = presenter.Describe(selectedExercise.Id, source);
        preview = presenter.Preview(Draft(), source);
        Fill(form);
    }

    public string Title { get; }

    /// <summary>The exercise of an existing goal stays. Another exercise is another goal.</summary>
    public bool CanChooseExercise => goalId is null;

    [ObservableProperty]
    private ExerciseCard selectedExercise;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsCurrentWeight))]
    private GoalForm form;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private GoalPreview preview;

    [ObservableProperty]
    private string reliableForecast = string.Empty;

    [ObservableProperty]
    private string fastForecast = string.Empty;

    [ObservableProperty]
    private int target;

    /// <summary>The user does not know what works today, so the first workout measures it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKnown), nameof(ShowsCurrentWeight))]
    private bool isUnknown;

    public bool IsKnown => !IsUnknown;

    public bool ShowsCurrentWeight => IsKnown && Form.HasWeight;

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

    public override async Task AppearingAsync()
    {
        source = await presenter.LoadAsync();
        if (!isLoaded && goalId is { } id && await goals.FindAsync(id) is { } goal)
        {
            Show(goal);
        }
        else
        {
            // Coming back to the page must not throw away what was already entered.
            var fresh = presenter.Describe(SelectedExercise.Id, source);
            Fill(
                isLoaded
                    ? fresh with
                    {
                        Target = Target,
                        CurrentMax = CurrentMax,
                        TargetWeight = fresh.TargetWeights.FirstOrDefault(choice => choice.Kilograms == TargetWeight?.Kilograms) ?? fresh.TargetWeight,
                        CurrentWeight = fresh.CurrentWeights.FirstOrDefault(choice => choice.Kilograms == CurrentWeight?.Kilograms) ?? fresh.CurrentWeight,
                    }
                    : fresh,
                isLoaded ? IsUnknown : null);
        }

        isLoaded = true;
    }

    partial void OnTargetChanged(int value) => Refresh();

    partial void OnCurrentMaxChanged(int value) => Refresh();

    partial void OnIsUnknownChanged(bool value) => Refresh();

    partial void OnTargetWeightChanged(WeightChoice? value) => Refresh();

    partial void OnCurrentWeightChanged(WeightChoice? value) => Refresh();

    partial void OnIsFastChanged(bool value) => Refresh();

    [RelayCommand]
    private async Task ChooseExerciseAsync()
    {
        if (await picker.PickAsync(isForGoal: true) is { } id && exercises.FirstOrDefault(exercise => exercise.Id == id) is { } chosen)
        {
            SelectedExercise = chosen;
            Fill(presenter.Describe(chosen.Id, source));
        }
    }

    [RelayCommand]
    private void ChooseReliable() => IsFast = false;

    [RelayCommand]
    private void ChooseFast() => IsFast = true;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (goalId is { } id)
        {
            await goals.UpdateAsync(id, Draft(), hasNewLevel: savedLevel != LevelNow());
        }
        else
        {
            await goals.CreateAsync(Draft());
        }

        await navigation.NavigateBack();
    }

    private bool CanSave() => Preview.IsComplete;

    private void Show(Goal goal)
    {
        SelectedExercise = exercises.FirstOrDefault(exercise => exercise.Id == goal.ExerciseId) ?? SelectedExercise;
        IsFast = goal.Pace == GoalPace.Fast;
        var form = presenter.Describe(goal.ExerciseId, source);
        Fill(
            form with
            {
                Target = goal.Target,
                CurrentMax = goal.IsUnmeasured() ? form.CurrentMax : goal.BestSet,
                TargetWeight = form.TargetWeights.FirstOrDefault(choice => choice.Kilograms == goal.TargetKilograms) ?? form.TargetWeight,
                CurrentWeight = form.CurrentWeights.FirstOrDefault(choice => choice.Kilograms == goal.BestKilograms) ?? form.CurrentWeight,
            },
            goal.IsUnmeasured());
        savedLevel = LevelNow();
    }

    private (int CurrentMax, double? Kilograms, bool IsUnknown) LevelNow() => IsUnknown ? (0, null, true) : (CurrentMax, CurrentWeight?.Kilograms, false);

    private void Fill(GoalForm next, bool? unknown = null)
    {
        isFilling = true;
        Form = next;
        Target = next.Target;
        CurrentMax = next.CurrentMax;
        IsUnknown = unknown ?? !next.IsKnown;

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
        if (isFilling)
        {
            return;
        }

        var draft = Draft();
        Preview = presenter.Preview(draft, source);
        ReliableForecast = presenter.Preview(draft with { Pace = GoalPace.Reliable }, source).ForecastText;
        FastForecast = presenter.Preview(draft with { Pace = GoalPace.Fast }, source).ForecastText;
    }

    private GoalDraft Draft() => new(
        SelectedExercise.Id,
        Math.Max(1, Target),
        IsUnknown ? 0 : CurrentMax,
        IsFast ? GoalPace.Fast : GoalPace.Reliable,
        GoalStyle.SingleSet,
        TargetWeight?.Kilograms,
        IsUnknown ? null : CurrentWeight?.Kilograms)
    {
        IsUnknown = IsUnknown,
    };
}
