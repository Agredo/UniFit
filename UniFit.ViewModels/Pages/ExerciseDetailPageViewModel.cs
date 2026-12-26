using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ExerciseDetailPageViewModel : PageViewModel
{
    private readonly ICatalogPresenter catalog;
    private readonly IWorkoutStarter starter;
    private readonly INavigationService navigation;

    public ExerciseDetailPageViewModel(ICatalogPresenter catalog, IWorkoutStarter starter, INavigationService navigation)
    {
        this.catalog = catalog;
        this.starter = starter;
        this.navigation = navigation;
        detail = catalog.Exercise(navigation.GetId());
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEasier), nameof(HasHarder), nameof(HasSources), nameof(HasPrimary), nameof(CanCreateGoal))]
    private ExerciseDetail detail;

    [ObservableProperty]
    private bool isMissingEquipment;

    public override async Task AppearingAsync() => IsMissingEquipment = await catalog.IsMissingEquipmentAsync(Detail.Card.Id);

    public bool HasEasier => Detail.Easier is not null;

    public bool HasHarder => Detail.Harder is not null;

    public bool HasSources => Detail.Sources.Count > 0;

    public bool HasPrimary => Detail.PrimaryText.Length > 0;

    public bool CanCreateGoal => catalog.GoalCandidates().Any(card => card.Id == Detail.Card.Id);

    [RelayCommand]
    private async Task ShowAsync(ExerciseCard? card)
    {
        if (card is not null)
        {
            Detail = catalog.Exercise(card.Id);
            await AppearingAsync();
        }
    }

    [RelayCommand]
    private async Task TrainAsync()
    {
        await starter.StartExerciseAsync(Detail.Card.Id);
        await navigation.GoToAsync(Routes.Workout);
    }

    [RelayCommand]
    private Task OpenEquipmentAsync() => navigation.GoToAsync(Routes.EquipmentRoot);

    [RelayCommand]
    private Task CreateGoalAsync() => navigation.GoToAsync(Routes.GoalEditor, Detail.Card.Id);
}
