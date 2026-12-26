using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class PlanDetailPageViewModel : PageViewModel
{
    private readonly ICatalogPresenter catalog;
    private readonly IPlanService plans;
    private readonly IWorkoutRunner runner;
    private readonly INavigationService navigation;
    private readonly string planId;

    public PlanDetailPageViewModel(ICatalogPresenter catalog, IPlanService plans, IWorkoutRunner runner, INavigationService navigation)
    {
        this.catalog = catalog;
        this.plans = plans;
        this.runner = runner;
        this.navigation = navigation;
        planId = navigation.GetId();
    }

    [ObservableProperty]
    private PlanDetail? detail;

    [ObservableProperty]
    private bool canActivate;

    [ObservableProperty]
    private bool canDeactivate;

    public override async Task AppearingAsync()
    {
        Detail = await catalog.PlanAsync(planId);
        CanActivate = Detail is { Card.IsActive: false };
        CanDeactivate = Detail is { Card.IsActive: true };
    }

    [RelayCommand]
    private async Task ActivateAsync()
    {
        await plans.ActivateAsync(planId);
        await AppearingAsync();
    }

    [RelayCommand]
    private async Task DeactivateAsync()
    {
        await plans.DeactivateAsync();
        await AppearingAsync();
    }

    [RelayCommand]
    private Task StartAsync(PlanWorkoutCard card)
    {
        runner.Start(card.Workout);
        return navigation.GoToAsync(Routes.Workout);
    }

    [RelayCommand]
    private Task OpenExerciseAsync(PlanExerciseRow row) => navigation.GoToAsync(Routes.ExerciseDetail, row.ExerciseId);
}
