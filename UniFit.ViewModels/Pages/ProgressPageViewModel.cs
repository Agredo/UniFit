using CommunityToolkit.Mvvm.ComponentModel;
using UniFit.Services.Presentation;

namespace UniFit.ViewModels.Pages;

public partial class ProgressPageViewModel(ITodayPresenter presenter) : PageViewModel
{
    [ObservableProperty]
    private ProgressOverview? overview;

    [ObservableProperty]
    private bool isEmpty;

    public override async Task AppearingAsync()
    {
        Overview = await presenter.GetProgressAsync();
        IsEmpty = Overview.TotalWorkouts == 0;
    }
}
