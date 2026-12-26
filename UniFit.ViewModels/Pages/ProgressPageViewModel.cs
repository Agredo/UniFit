using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ProgressPageViewModel(
    IProgressPresenter presenter,
    IWorkoutLogService log,
    IDialogService dialogs,
    ILocalizationService localization,
    INavigationService navigation) : PageViewModel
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
    private async Task DeleteWorkoutAsync(HistoryRow workout)
    {
        var confirmed = await dialogs.ConfirmAsync(
            localization["History_DeleteTitle"],
            localization.Format("History_DeleteMessage", workout.Title, workout.Date),
            localization["Common_Delete"],
            localization["Common_Cancel"]);
        if (confirmed)
        {
            await log.DeleteAsync(workout.Id);
            await AppearingAsync();
        }
    }

    [RelayCommand]
    private Task OpenBadgesAsync() => navigation.GoToAsync(Routes.Badges);

    [RelayCommand]
    private Task OpenProfileAsync() => navigation.GoToAsync(Routes.ProfileRoot);
}
