using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ExerciseDetailPageViewModel : PageViewModel
{
    private readonly ICatalogPresenter catalog;
    private readonly INavigationService navigation;

    public ExerciseDetailPageViewModel(ICatalogPresenter catalog, INavigationService navigation)
    {
        this.catalog = catalog;
        this.navigation = navigation;
        detail = catalog.Exercise(navigation.GetId());
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEasier), nameof(HasHarder), nameof(HasSources), nameof(HasPrimary), nameof(CanCreateGoal))]
    private ExerciseDetail detail;

    public bool HasEasier => Detail.Easier is not null;

    public bool HasHarder => Detail.Harder is not null;

    public bool HasSources => Detail.Sources.Count > 0;

    public bool HasPrimary => Detail.PrimaryText.Length > 0;

    public bool CanCreateGoal => catalog.GoalCandidates().Any(card => card.Id == Detail.Card.Id);

    [RelayCommand]
    private void Show(ExerciseCard? card)
    {
        if (card is not null)
        {
            Detail = catalog.Exercise(card.Id);
        }
    }

    [RelayCommand]
    private Task CreateGoalAsync() => navigation.GoToAsync(Routes.GoalEditor, Detail.Card.Id);
}
