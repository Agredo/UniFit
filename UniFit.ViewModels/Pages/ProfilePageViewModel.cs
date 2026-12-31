using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Profile;
using UniFit.Services.Support;

namespace UniFit.ViewModels.Pages;

public partial class ProfilePageViewModel(
    IProfilePresenter presenter,
    IProfileService profiles,
    IDialogService dialogs,
    ILocalizationService localization,
    ISupporterService supporter) : PageViewModel
{
    public bool IsSupporter => supporter.IsSupporter;

    [ObservableProperty]
    private IReadOnlyList<FilterOption> sexOptions = [];

    [ObservableProperty]
    private IReadOnlyList<FilterOption> activityOptions = [];

    [ObservableProperty]
    private string birthYear = string.Empty;

    [ObservableProperty]
    private FilterOption? selectedSex;

    [ObservableProperty]
    private string height = string.Empty;

    [ObservableProperty]
    private string weight = string.Empty;

    [ObservableProperty]
    private string restingHeartRate = string.Empty;

    [ObservableProperty]
    private string maximumHeartRate = string.Empty;

    [ObservableProperty]
    private FilterOption? selectedActivity;

    [ObservableProperty]
    private string otherMinutes = string.Empty;

    [ObservableProperty]
    private int weeklyTarget;

    [ObservableProperty]
    private ProfileOverview? overview;

    [ObservableProperty]
    private string errorText = string.Empty;

    public override async Task AppearingAsync()
    {
        OnPropertyChanged(nameof(IsSupporter));
        Overview = await presenter.GetAsync();
        var input = Overview.Input;
        SexOptions = presenter.SexOptions();
        ActivityOptions = presenter.ActivityOptions();
        BirthYear = input.BirthYear;
        SelectedSex = SexOptions.First(option => option.Key == input.SexKey);
        Height = input.Height;
        Weight = input.Weight;
        RestingHeartRate = input.RestingHeartRate;
        MaximumHeartRate = input.MaximumHeartRate;
        SelectedActivity = ActivityOptions.First(option => option.Key == input.ActivityKey);
        OtherMinutes = input.OtherMinutes;
        WeeklyTarget = input.WeeklyTarget;
        ErrorText = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var input = new ProfileInput(
            BirthYear, SelectedSex?.Key, Height, Weight, RestingHeartRate, MaximumHeartRate, SelectedActivity?.Key, OtherMinutes, WeeklyTarget);
        ErrorText = await presenter.SaveAsync(input) ?? string.Empty;
        if (ErrorText.Length == 0)
        {
            Overview = await presenter.GetAsync();
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        var confirmed = await dialogs.ConfirmAsync(
            localization["Profile_DeleteTitle"],
            localization["Profile_DeleteMessage"],
            localization["Common_Delete"],
            localization["Common_Cancel"]);
        if (confirmed)
        {
            await profiles.DeleteAsync();
            await AppearingAsync();
        }
    }
}
