using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Settings;
using UniFit.Services.Sharing;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;
using UniFit.ViewModels.Plans;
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
    private readonly PlanFlow flow;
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
        PlanFlow flow,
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
        this.flow = flow;
        this.sharing = sharing;
        this.share = share;
        this.navigation = navigation;
        planId = navigation.GetId();
        IsDraft = planId == Routes.DraftId;
        Has3DBody = figures.Shows3D(settings);
    }

    /// <summary>A suggestion that nobody has saved yet.</summary>
    public bool IsDraft { get; }

    public bool IsSaved => !IsDraft;

    /// <summary>One figure to turn. Otherwise the front and the back stand side by side.</summary>
    public bool Has3DBody { get; }

    public bool HasFlatBody => !Has3DBody;

    /// <summary>Some muscles are not trained, neither mainly nor along the way.</summary>
    [ObservableProperty]
    private bool hasMissing;

    [ObservableProperty]
    private PlanDetail? detail;

    [ObservableProperty]
    private bool hasPrimary;

    [ObservableProperty]
    private bool hasSecondary;

    /// <summary>Plans with only cardio or yoga have no sets to count.</summary>
    [ObservableProperty]
    private bool hasMuscles;

    /// <summary>The user follows the plan, so there is something to say about where they stand.</summary>
    [ObservableProperty]
    private bool hasState;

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
        Detail = IsDraft ? await catalog.DescribeAsync(editor.Draft) : await catalog.PlanAsync(planId);
        HasState = Detail is { State: not null };
        CanActivate = Detail is { Card.IsActive: false };
        CanDeactivate = Detail is { Card.IsActive: true };
        IsOwn = IsSaved && Detail is { Card.IsOwn: true };
        IsBuiltIn = IsSaved && Detail is { Card.IsOwn: false };
        HasPrimary = Detail is { PrimaryMuscles.Count: > 0 };
        HasSecondary = Detail is { SecondaryMuscles.Count: > 0 };
        HasMuscles = Detail is { Muscles.Count: > 0 };
        HasMissing = Detail is { } plan && plan.PrimaryMuscles.Concat(plan.SecondaryMuscles).Distinct().Count() < Enum.GetValues<Muscle>().Length;
    }

    [RelayCommand]
    private async Task ActivateAsync()
    {
        if (IsDraft)
        {
            await flow.StartDraftAsync();
        }
        else if (await plans.FindAsync(planId) is { } plan)
        {
            await flow.StartAsync(plan);
        }
    }

    [RelayCommand]
    private async Task DeactivateAsync()
    {
        await flow.EndAsync();
        await AppearingAsync();
    }

    /// <summary>Keeps the suggestion for later.</summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        var id = await editor.SaveDraftAsync();
        await navigation.ShellNavigationTo(Routes.PlansRoot);
        await navigation.GoToAsync(Routes.PlanDetail, id);
    }

    /// <summary>Changes an own plan or the suggestion, copies a built-in plan.</summary>
    [RelayCommand]
    private Task EditAsync() => OpenEditorAsync(isSuggesting: false);

    /// <summary>The same, but starts with exercises for what is missing.</summary>
    [RelayCommand]
    private Task SuggestAsync() => OpenEditorAsync(isSuggesting: true);

    private async Task OpenEditorAsync(bool isSuggesting)
    {
        if (IsSaved)
        {
            await editor.StartFromPlanAsync(planId);
        }

        await navigation.EditPlanAsync(isSuggesting);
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
    private Task OpenExerciseAsync(PlanExerciseRow row) =>
        IsDraft ? navigation.LookAtExerciseAsync(row.ExerciseId) : navigation.GoToAsync(Routes.ExerciseDetail, row.ExerciseId);
}
