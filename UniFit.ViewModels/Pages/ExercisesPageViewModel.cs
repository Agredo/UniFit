using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ExercisesPageViewModel(ICatalogPresenter catalog, INavigationService navigation) : PageViewModel
{
    [ObservableProperty]
    private IReadOnlyList<FilterOption> filters = [];

    [ObservableProperty]
    private FilterOption? selectedFilter;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<ExerciseCard> exercises = [];

    public override Task AppearingAsync()
    {
        var current = catalog.ExerciseFilters();
        if (!Filters.SequenceEqual(current))
        {
            // First visit, or the language changed.
            var key = SelectedFilter?.Key;
            Filters = current;
            SelectedFilter = current.First(filter => filter.Key == key);
            Load();
        }

        return Task.CompletedTask;
    }

    partial void OnSearchTextChanged(string value) => Load();

    partial void OnSelectedFilterChanged(FilterOption? value) => Load();

    [RelayCommand]
    private Task OpenAsync(ExerciseCard card) => OnOpenAsync(card);

    /// <summary>A tap on the card does something else, so the details need a button of their own.</summary>
    public virtual bool HasDetailsButton => false;

    [RelayCommand]
    private Task ShowDetailsAsync(ExerciseCard card) => OnShowDetailsAsync(card);

    protected virtual Task OnShowDetailsAsync(ExerciseCard card) => navigation.LookAtExerciseAsync(card.Id);

    protected INavigationService Navigation => navigation;

    protected virtual Task OnOpenAsync(ExerciseCard card) => navigation.GoToAsync(Routes.ExerciseDetail, card.Id);

    private void Load() => Exercises = Select(catalog.Exercises(SearchText, SelectedFilter?.Key));

    /// <summary>Lets a list with a purpose leave out what does not fit.</summary>
    protected virtual IReadOnlyList<ExerciseCard> Select(IReadOnlyList<ExerciseCard> cards) => cards;
}
