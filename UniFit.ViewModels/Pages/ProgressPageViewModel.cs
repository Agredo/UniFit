using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ProgressPageViewModel(IProgressPresenter presenter, INavigationService navigation) : PageViewModel
{
    [ObservableProperty]
    private ProgressOverview? overview;

    [ObservableProperty]
    private bool isEmpty;

    public override async Task AppearingAsync()
    {
        Overview = await presenter.GetProgressAsync();
        IsEmpty = !Overview.HasWorkouts;
    }

    [RelayCommand]
    private Task OpenBadgesAsync() => navigation.GoToAsync(Routes.Badges);

    [RelayCommand]
    private Task OpenProfileAsync() => navigation.GoToAsync(Routes.ProfileRoot);
}
