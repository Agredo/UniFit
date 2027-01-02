using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Training;

namespace UniFit.ViewModels.Pages;

public partial class WorkoutPageViewModel : PageViewModel
{
    private const int ExtraRestSeconds = 15;

    private readonly IWorkoutRunner runner;
    private readonly IWorkoutPresenter presenter;
    private readonly IWorkoutCompletionService completion;
    private readonly IProgressPresenter progress;
    private readonly INavigationService navigation;
    private readonly IDialogService dialogs;
    private readonly ILocalizationService localization;
    private readonly ITutorialEngine tutorial;
    private int shownStep;

    public WorkoutPageViewModel(
        IWorkoutRunner runner,
        IWorkoutPresenter presenter,
        IWorkoutCompletionService completion,
        IProgressPresenter progress,
        INavigationService navigation,
        IDialogService dialogs,
        ILocalizationService localization,
        ITutorialEngine tutorial)
    {
        this.runner = runner;
        this.presenter = presenter;
        this.completion = completion;
        this.progress = progress;
        this.navigation = navigation;
        this.dialogs = dialogs;
        this.localization = localization;
        this.tutorial = tutorial;
        view = presenter.Describe(runner);
        amount = view.SuggestedAmount;
    }

    [ObservableProperty]
    private WorkoutView view;

    /// <summary>Repetitions the user reports for the current set.</summary>
    [ObservableProperty]
    private int amount;

    /// <summary>Only replaced when the exercise changes, so an open list does not close every second.</summary>
    [ObservableProperty]
    private IReadOnlyList<WeightChoice> weights = [];

    [ObservableProperty]
    private WeightChoice? selectedWeight;

    partial void OnSelectedWeightChanged(WeightChoice? value)
    {
        if (value is not null)
        {
            runner.SetWeight(value.Kilograms);
        }
    }

    public override Task AppearingAsync()
    {
        runner.Changed -= OnRunnerChanged;
        runner.Changed += OnRunnerChanged;
        Show();
        ReportStart();
        return Task.CompletedTask;
    }

    /// <summary>The first workout in rounds gets an explanation.</summary>
    private void ReportStart()
    {
        if (runner is { Phase: WorkoutPhase.Ready, StepIndex: 0, Workout: { IsCircuit: true } workout })
        {
            if (workout.Steps.Any(step => step.Side > 0))
            {
                tutorial.Report(GuidanceEvents.SidesPlanned);
            }

            tutorial.Report(GuidanceEvents.CircuitStarted);
        }
    }

    public override void Disappearing() => runner.Changed -= OnRunnerChanged;

    /// <summary>Everything is laid out, the first set begins.</summary>
    [RelayCommand]
    private void Begin()
    {
        runner.Begin();
        ReportStart();
    }

    [RelayCommand]
    private void CompleteSet() => runner.CompleteSet(Amount);

    /// <summary>After a set that looks for the right weight. The answer decides about the next one.</summary>
    [RelayCommand]
    private void CompleteEasySet() => runner.CompleteSet(Amount, Effort.Easy);

    [RelayCommand]
    private void CompleteRightSet() => runner.CompleteSet(Amount, Effort.Right);

    [RelayCommand]
    private void CompleteHardSet() => runner.CompleteSet(Amount, Effort.Hard);

    [RelayCommand]
    private void StartTimer() => runner.StartTimer();

    [RelayCommand]
    private void StopTimer() => runner.StopTimer();

    [RelayCommand]
    private void SkipRest() => runner.SkipRest();

    [RelayCommand]
    private void ExtendRest() => runner.ExtendRest(ExtraRestSeconds);

    [RelayCommand]
    private Task FinishEasyAsync() => FinishAsync(Effort.Easy);

    [RelayCommand]
    private Task FinishRightAsync() => FinishAsync(Effort.Right);

    [RelayCommand]
    private Task FinishHardAsync() => FinishAsync(Effort.Hard);

    [RelayCommand]
    private void TogglePause()
    {
        if (runner.IsPaused)
        {
            runner.Resume();
        }
        else
        {
            runner.Pause();
        }
    }

    [RelayCommand]
    private async Task CloseAsync()
    {
        if (runner.Phase == WorkoutPhase.Preparing)
        {
            runner.Cancel();
            await navigation.NavigateBack();
            return;
        }

        // The clock must not run on behind the question.
        var wasPaused = runner.IsPaused;
        runner.Pause();

        var save = localization["Workout_SaveSoFar"];
        var discard = localization["Workout_CancelConfirm"];
        string[] options = runner.Results.Count > 0 ? [save, discard] : [discard];
        var choice = await dialogs.ShowActionSheetAsync(localization["Workout_CancelTitle"], localization["Common_Continue"], options);
        if (choice == save)
        {
            runner.FinishEarly();
        }
        else if (choice == discard)
        {
            runner.Cancel();
            await navigation.NavigateBack();
        }
        else if (!wasPaused)
        {
            runner.Resume();
        }
    }

    private async Task FinishAsync(Effort effort)
    {
        Disappearing();
        var reward = await completion.CompleteAsync(runner, effort);
        tutorial.Report(GuidanceEvents.WorkoutFinished);
        if (reward is { IsSpecial: true })
        {
            var text = progress.Describe(reward);
            await dialogs.AlertAsync(text.Title, text.Message, localization["Common_Great"]);
        }

        await navigation.NavigateBack();
    }

    private void OnRunnerChanged(object? sender, EventArgs e) => Show();

    private void Show()
    {
        var previous = View;
        View = presenter.Describe(runner);
        if (View.ShowWeight && !Weights.SequenceEqual(View.Weights))
        {
            // Without a selection in between, the old choice would be written to the new exercise.
            SelectedWeight = null;
            Weights = View.Weights;
        }

        if (View.ShowWeight)
        {
            SelectedWeight = Weights.FirstOrDefault(weight => weight.Kilograms == View.Kilograms);
        }

        if (View.ShowAmount && (!previous.ShowAmount || shownStep != runner.StepIndex))
        {
            Amount = View.SuggestedAmount;
            shownStep = runner.StepIndex;
        }
    }
}
