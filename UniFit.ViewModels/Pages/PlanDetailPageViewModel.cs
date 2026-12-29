using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Settings;
using UniFit.Services.Sharing;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;
using UniFit.ViewModels.Sharing;

namespace UniFit.ViewModels.Pages;

public partial class PlanDetailPageViewModel : PageViewModel
{
    private readonly ICatalogPresenter catalog;
    private readonly IPlanService plans;
    private readonly IPlanEditorService editor;
    private readonly IDialogService dialogs;
    private readonly ILocalizationService localization;
    private readonly IWorkoutStarter starter;
    private readonly INavigationService navigation;
    private readonly ITutorialEngine tutorial;
    private readonly ISharingService sharing;
    private readonly ShareFlow share;
    private readonly string planId;

    public PlanDetailPageViewModel(
        ICatalogPresenter catalog,
        IPlanService plans,
        IPlanEditorService editor,
        IWorkoutStarter starter,
        INavigationService navigation,
        IDialogService dialogs,
        ILocalizationService localization,
        ITutorialEngine tutorial,
        ISharingService sharing,
        ShareFlow share,
        IFigureSupport figures,
        IAppSettings settings)
    {
        this.catalog = catalog;
        this.plans = plans;
        this.editor = editor;
        this.dialogs = dialogs;
        this.localization = localization;
        this.starter = starter;
        this.tutorial = tutorial;
        this.sharing = sharing;
        this.share = share;
        this.navigation = navigation;
        planId = navigation.GetId();
        Has3DBody = figures.Has3D && settings.Figure != FigureStyle.Flat;
    }

    /// <summary>One figure to turn. Otherwise the front and the back stand side by side.</summary>
    public bool Has3DBody { get; }

    public bool HasFlatBody => !Has3DBody;

    [ObservableProperty]
    private PlanDetail? detail;

    [ObservableProperty]
    private bool hasPrimary;

    [ObservableProperty]
    private bool hasSecondary;

    /// <summary>Plans with only cardio or yoga have no sets to count.</summary>
    [ObservableProperty]
    private bool hasMuscles;

    [ObservableProperty]
    private bool canActivate;

    [ObservableProperty]
    private bool canDeactivate;

    [ObservableProperty]
    private bool isOwn;

    [ObservableProperty]
    private bool isBuiltIn;

    public override async Task AppearingAsync()
    {
        Detail = await catalog.PlanAsync(planId);
        CanActivate = Detail is { Card.IsActive: false };
        CanDeactivate = Detail is { Card.IsActive: true };
        IsOwn = Detail is { Card.IsOwn: true };
        IsBuiltIn = Detail is { Card.IsOwn: false };
        HasPrimary = Detail is { PrimaryMuscles.Count: > 0 };
        HasSecondary = Detail is { SecondaryMuscles.Count: > 0 };
        HasMuscles = Detail is { Muscles.Count: > 0 };
    }

    [RelayCommand]
    private async Task ActivateAsync()
    {
        await plans.ActivateAsync(planId);
        tutorial.Report(GuidanceEvents.PlanStarted);
        await AppearingAsync();
    }

    [RelayCommand]
    private async Task DeactivateAsync()
    {
        await plans.DeactivateAsync();
        await AppearingAsync();
    }

    /// <summary>Changes an own plan, copies a built-in one.</summary>
    [RelayCommand]
    private async Task EditAsync()
    {
        await editor.StartFromPlanAsync(planId);
        await navigation.GoToAsync(Routes.PlanEditor);
    }

    [RelayCommand]
    private async Task ShareAsync() => await share.ShareAsync(await sharing.FromPlanAsync(planId));

    [RelayCommand]
    private async Task DeleteAsync()
    {
        var confirmed = await dialogs.ConfirmAsync(
            localization["Plan_DeleteTitle"],
            localization.Format("Plan_DeleteMessage", Detail?.Card.Name ?? string.Empty),
            localization["Common_Delete"],
            localization["Common_Cancel"]);
        if (confirmed)
        {
            await plans.DeleteUserPlanAsync(planId);
            await navigation.NavigateBack();
        }
    }

    [RelayCommand]
    private async Task StartAsync(PlanWorkoutCard card)
    {
        await starter.StartAsync(card.Workout);
        await navigation.GoToAsync(Routes.Workout);
    }

    [RelayCommand]
    private Task OpenEquipmentAsync() => navigation.GoToAsync(Routes.EquipmentRoot);

    [RelayCommand]
    private Task OpenExerciseAsync(PlanExerciseRow row) => navigation.GoToAsync(Routes.ExerciseDetail, row.ExerciseId);
}
