using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;
using UniFit.ViewModels.Plans;
using UniFit.ViewModels.Sharing;

namespace UniFit.ViewModels.Pages;

public partial class PlansPageViewModel(ICatalogPresenter catalog, INavigationService navigation, PlanFlow flow, ShareFlow share) : PageViewModel
{
    [ObservableProperty]
    private IReadOnlyList<FilterOption> filters = [];

    [ObservableProperty]
    private FilterOption? selectedFilter;

    [ObservableProperty]
    private IReadOnlyList<PlanCard> plans = [];

    public override Task AppearingAsync()
    {
        var current = catalog.PlanFilters();
        if (!Filters.SequenceEqual(current))
        {
            // First visit, or the language changed.
            var key = SelectedFilter?.Key;
            Filters = current;
            SelectedFilter = current.First(filter => filter.Key == key);
        }

        return LoadAsync();
    }

    partial void OnSelectedFilterChanged(FilterOption? value) => _ = LoadAsync();

    [RelayCommand]
    private Task OpenAsync(PlanCard card) => navigation.GoToAsync(Routes.PlanDetail, card.Id);

    [RelayCommand]
    private Task CreateAsync() => flow.CreateAsync();

    [RelayCommand]
    private async Task ImportAsync()
    {
        await share.ImportAsync();
        await LoadAsync();
    }

    private async Task LoadAsync() => Plans = await catalog.PlansAsync(SelectedFilter?.Key);
}
