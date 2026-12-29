using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Equipment;
using UniFit.Services.Equipment;
using UniFit.Services.Guidance;
using UniFit.Services.Presentation;
using UniFit.Services.Sharing;
using UniFit.ViewModels.Sharing;

namespace UniFit.ViewModels.Pages;

public partial class EquipmentPageViewModel(IEquipmentPresenter presenter, IEquipmentService equipment, ITutorialEngine tutorial, ISharingService sharing, ShareFlow share) : PageViewModel
{
    // Switches also report the values that are only being loaded.
    private bool isLoading;

    [ObservableProperty]
    private EquipmentOverview? overview;

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private IReadOnlyList<FilterOption> typeOptions = [];

    [ObservableProperty]
    private FilterOption? selectedType;

    [ObservableProperty]
    private string weight = string.Empty;

    [ObservableProperty]
    private int count = 2;

    [ObservableProperty]
    private string errorText = string.Empty;

    [ObservableProperty]
    private bool hasBench;

    [ObservableProperty]
    private bool hasRack;

    [ObservableProperty]
    private bool hasPullUpBar;

    public override async Task AppearingAsync()
    {
        var options = presenter.TypeOptions();
        if (!TypeOptions.SequenceEqual(options))
        {
            // First visit, or the language changed.
            var key = SelectedType?.Key ?? options[0].Key;
            TypeOptions = options;
            SelectedType = options.First(option => option.Key == key);
        }

        await LoadAsync();
    }

    partial void OnHasBenchChanged(bool value) => _ = SetAvailableAsync(EquipmentType.Bench, value);

    partial void OnHasRackChanged(bool value) => _ = SetAvailableAsync(EquipmentType.Rack, value);

    partial void OnHasPullUpBarChanged(bool value) => _ = SetAvailableAsync(EquipmentType.PullUpBar, value);

    [RelayCommand]
    private async Task AddAsync()
    {
        ErrorText = await presenter.AddAsync(SelectedType?.Key, Weight, Count) ?? string.Empty;
        if (ErrorText.Length == 0)
        {
            Weight = string.Empty;
            tutorial.Report(GuidanceEvents.WeightsEntered);
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(EquipmentCard card)
    {
        await equipment.DeleteAsync(card.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ShareAsync() => await share.ShareAsync(await sharing.FromEquipmentAsync());

    [RelayCommand]
    private async Task ImportAsync()
    {
        await share.ImportAsync();
        await LoadAsync();
    }

    private Task SetAvailableAsync(EquipmentType type, bool isAvailable) =>
        isLoading ? Task.CompletedTask : equipment.SetAvailableAsync(type, isAvailable);

    private async Task LoadAsync()
    {
        var current = await presenter.GetAsync();
        isLoading = true;
        Overview = current;
        IsEmpty = current.Items.Count == 0;
        HasBench = current.HasBench;
        HasRack = current.HasRack;
        HasPullUpBar = current.HasPullUpBar;
        isLoading = false;
    }
}
