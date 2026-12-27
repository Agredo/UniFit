using System.Collections.ObjectModel;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Training;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Reminders;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class TodayPageViewModel(
    IWelcomeService welcome,
    ITodayPresenter presenter,
    IGoalService goals,
    IReminderService reminders,
    IWorkoutStarter starter,
    INavigationService navigation,
    IDialogService dialogs,
    ILocalizationService localization) : PageViewModel
{
    [ObservableProperty]
    private ActivePlanCard? plan;

    [ObservableProperty]
    private bool hasPlan;

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private WeekTargetCard? week;

    public ObservableCollection<GoalCard> Goals { get; } = [];

    public override async Task AppearingAsync()
    {
        await welcome.ShowIfDueAsync();
        var today = await presenter.GetTodayAsync();
        Goals.Clear();
        foreach (var goal in today.Goals)
        {
            Goals.Add(goal);
        }

        Plan = today.Plan;
        HasPlan = today.Plan is not null;
        IsEmpty = today.Goals.Count == 0;
        Week = today.Week;

        // Runs at every start and after every change to the goals.
        await reminders.RefreshAsync();
    }

    [RelayCommand]
    private Task AddGoalAsync() => navigation.GoToAsync(Routes.GoalEditor);

    [RelayCommand]
    private Task StartGoalAsync(GoalCard card) => StartAsync(card.Workout);

    [RelayCommand]
    private Task StartPlanAsync() => StartAsync(Plan?.Workout);

    [RelayCommand]
    private Task OpenPlanAsync() => Plan is { } card ? navigation.GoToAsync(Routes.PlanDetail, card.PlanId) : Task.CompletedTask;

    [RelayCommand]
    private Task OpenExerciseAsync(GoalCard card) => navigation.GoToAsync(Routes.ExerciseDetail, card.ExerciseId);

    [RelayCommand]
    private async Task RaiseGoalAsync(GoalCard card)
    {
        await goals.RaiseTargetAsync(card.Id);
        await AppearingAsync();
    }

    [RelayCommand]
    private async Task DeleteGoalAsync(GoalCard card)
    {
        var confirmed = await dialogs.ConfirmAsync(
            localization["Goal_DeleteTitle"],
            localization.Format("Goal_DeleteMessage", card.Name),
            localization["Common_Delete"],
            localization["Common_Cancel"]);
        if (confirmed)
        {
            await goals.DeleteAsync(card.Id);
            await AppearingAsync();
        }
    }

    private async Task StartAsync(Workout? workout)
    {
        if (workout is null)
        {
            return;
        }

        await starter.StartAsync(workout);
        await navigation.GoToAsync(Routes.Workout);
    }
}
