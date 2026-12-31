using System.Collections.ObjectModel;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Tutorial;
using AgredoApplication.WhatsNew;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Reminders;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;
using UniFit.ViewModels.Plans;

namespace UniFit.ViewModels.Pages;

public partial class TodayPageViewModel(
    IWelcomeService welcome,
    IWhatsNewPresenter whatsNew,
    ITodayPresenter presenter,
    IGoalService goals,
    IReminderService reminders,
    IWorkoutStarter starter,
    PlanFlow flow,
    ITutorialEngine tutorial,
    INavigationService navigation,
    IDialogService dialogs,
    ILocalizationService localization) : PageViewModel
{
    private bool knowsPlan;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPlan), nameof(HasNoPlan), nameof(CanStart), nameof(IsDone), nameof(IsCompleted), nameof(IsRunning))]
    private ActivePlanCard? plan;

    [ObservableProperty]
    private bool hasGoals;

    /// <summary>The running plan leaves out a goal, but could take it in.</summary>
    [ObservableProperty]
    private bool canTakeGoals;

    [ObservableProperty]
    private WeekTargetCard? week;

    /// <summary>What to do without a plan. People with goals need one to reach them.</summary>
    [ObservableProperty]
    private string noPlanText = string.Empty;

    public bool HasPlan => Plan is not null;

    public bool HasNoPlan => !HasPlan;

    public bool CanStart => Plan is { IsOpen: true };

    public bool IsDone => Plan is { IsDoneToday: true, IsCompleted: false };

    public bool IsCompleted => Plan is { IsCompleted: true };

    public bool IsRunning => Plan is { IsCompleted: false };

    public ObservableCollection<GoalCard> Goals { get; } = [];

    public override async Task AppearingAsync()
    {
        await welcome.ShowIfDueAsync();
        await LoadAsync();

        // Runs at every start and after every change to the plan.
        await reminders.RefreshAsync();
        await whatsNew.ShowIfNewAsync();
    }

    [RelayCommand]
    private Task AddGoalAsync() => navigation.GoToAsync(Routes.GoalEditor);

    [RelayCommand]
    private async Task StartPlanAsync()
    {
        if (Plan is { } card)
        {
            await starter.StartAsync(card.Workout);
            await navigation.GoToAsync(Routes.Workout);
        }
    }

    [RelayCommand]
    private Task OpenPlanAsync() => Plan is { } card ? navigation.GoToAsync(Routes.PlanDetail, card.PlanId) : Task.CompletedTask;

    [RelayCommand]
    private Task OpenExerciseAsync(PlanExerciseRow row) => navigation.GoToAsync(Routes.ExerciseDetail, row.ExerciseId);

    [RelayCommand]
    private Task CreatePlanAsync() => flow.CreateAsync();

    [RelayCommand]
    private Task ChoosePlanAsync() => navigation.ShellNavigationTo(Routes.PlansRoot);

    [RelayCommand]
    private async Task TakeGoalsAsync()
    {
        await flow.TakeGoalsAsync();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenGoalAsync(GoalCard card)
    {
        var (edit, look, delete) = (localization["Goal_Edit"], localization["Goal_ShowExercise"], localization["Common_Delete"]);
        string[] options = card.IsReached ? [card.RaiseText, edit, look, delete] : [edit, look, delete];
        var choice = await dialogs.ShowActionSheetAsync(card.Name, localization["Common_Cancel"], options);
        if (choice == edit)
        {
            await navigation.GoToAsync(Routes.GoalEditor, card.Id.ToString());
        }
        else if (choice == look)
        {
            await navigation.GoToAsync(Routes.ExerciseDetail, card.ExerciseId);
        }
        else if (choice == delete)
        {
            await DeleteGoalAsync(card);
        }
        else if (choice == card.RaiseText)
        {
            await RaiseGoalAsync(card);
        }
    }

    [RelayCommand]
    private async Task RaiseGoalAsync(GoalCard card)
    {
        await goals.RaiseTargetAsync(card.Id);
        await LoadAsync();
    }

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
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var today = await presenter.GetTodayAsync();
        Goals.Clear();
        foreach (var goal in today.Goals)
        {
            Goals.Add(goal);
        }

        Plan = today.Plan;
        HasGoals = today.Goals.Count > 0;
        CanTakeGoals = today.Goals.Any(goal => goal.CanTake);
        NoPlanText = localization[HasGoals ? "Today_NoPlanWithGoals" : "Today_NoPlanText"];
        Week = today.Week;
        if (HasPlan && !knowsPlan)
        {
            // Also ticks the first steps of people whose plan came from another device or a backup.
            knowsPlan = true;
            tutorial.Report(GuidanceEvents.PlanStarted);
        }
    }
}
