using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Settings;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ExercisesPageViewModel(
    ICatalogPresenter catalog,
    INavigationService navigation,
    ILocalizationService localization,
    IFigureSupport figures,
    IAppSettings settings) : PageViewModel
{
    private IReadOnlyList<Muscle> missing = [];

    [ObservableProperty]
    private IReadOnlyList<FilterOption> filters = [];

    [ObservableProperty]
    private FilterOption? selectedFilter;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<ExerciseCard> exercises = [];

    /// <summary>The figure to tap is open above the list.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBodyClosed))]
    private bool isBodyOpen;

    [ObservableProperty]
    private string bodyHint = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<FilterOption> regions = [];

    /// <summary>Null while a single muscle is chosen on the figure.</summary>
    [ObservableProperty]
    private FilterOption? selectedRegion;

    /// <summary>The list only shows exercises for these. Empty means all.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMuscles))]
    private IReadOnlyList<Muscle> muscles = [];

    [ObservableProperty]
    private string muscleText = string.Empty;

    public bool IsBodyClosed => !IsBodyOpen;

    public bool HasMuscles => Muscles.Count > 0;

    public override async Task AppearingAsync()
    {
        missing = await FindMissingAsync();
        BodyHint = localization[figures.Shows3D(settings) ? "Exercises_TapOrTurn" : "Exercises_Tap"];

        // Only when something is different, otherwise the list would jump back to the top.
        var hasNewRegions = UpdateRegions();
        if (UpdateFilters() || hasNewRegions)
        {
            Load();
        }
    }

    partial void OnSearchTextChanged(string value) => Load();

    partial void OnSelectedFilterChanged(FilterOption? value) => Load();

    partial void OnSelectedRegionChanged(FilterOption? value)
    {
        if (value is not null)
        {
            Muscles = catalog.MusclesOf(value.Key, missing);
            Load();
        }
    }

    [RelayCommand]
    private void ToggleBody() => IsBodyOpen = !IsBodyOpen;

    /// <summary>A tap on the figure. The same muscle again shows everything.</summary>
    [RelayCommand]
    private void SelectMuscle(Muscle muscle)
    {
        if (Muscles is [var only] && only == muscle)
        {
            ClearMuscles();
            return;
        }

        SelectedRegion = null;
        Muscles = [muscle];
        Load();
    }

    [RelayCommand]
    private void ClearMuscles()
    {
        Muscles = [];
        SelectedRegion = Regions.Count > 0 ? Regions[0] : null;
        Load();
    }

    [RelayCommand]
    private Task OpenAsync(ExerciseCard card) => OnOpenAsync(card);

    /// <summary>A tap on the card does something else, so the details need a button of their own.</summary>
    public virtual bool HasDetailsButton => false;

    [RelayCommand]
    private Task ShowDetailsAsync(ExerciseCard card) => OnShowDetailsAsync(card);

    protected virtual Task OnShowDetailsAsync(ExerciseCard card) => navigation.LookAtExerciseAsync(card.Id);

    protected INavigationService Navigation => navigation;

    protected virtual Task OnOpenAsync(ExerciseCard card) => navigation.GoToAsync(Routes.ExerciseDetail, card.Id);

    /// <summary>What the plan leaves out: here the running one, while editing the open one.</summary>
    protected virtual Task<IReadOnlyList<Muscle>> FindMissingAsync() => catalog.MissingInPlanAsync();

    /// <summary>Lets a list with a purpose leave out what does not fit.</summary>
    protected virtual IReadOnlyList<ExerciseCard> Select(IReadOnlyList<ExerciseCard> cards) => cards;

    /// <summary>First visit, or the language changed.</summary>
    private bool UpdateFilters()
    {
        var current = catalog.ExerciseFilters();
        if (Filters.SequenceEqual(current))
        {
            return false;
        }

        var key = SelectedFilter?.Key;
        Filters = current;
        SelectedFilter = current.First(filter => filter.Key == key);
        return true;
    }

    /// <summary>The same for the regions, and the plan can leave out something else now.</summary>
    private bool UpdateRegions()
    {
        var current = catalog.RegionFilters(missing.Count > 0);
        var key = SelectedRegion?.Key;
        if (Regions.SequenceEqual(current) && (key is null || Muscles.SequenceEqual(catalog.MusclesOf(key, missing))))
        {
            return false;
        }

        var isSingleMuscle = key is null && Muscles.Count > 0;
        SelectedRegion = null;
        Regions = current;
        SelectedRegion = isSingleMuscle ? null : current.FirstOrDefault(region => region.Key == key) ?? current[0];
        return true;
    }

    private void Load()
    {
        Exercises = Select(catalog.Exercises(SearchText, SelectedFilter?.Key, Muscles));
        MuscleText = catalog.MuscleFilterText(SelectedRegion?.Name, Muscles, Exercises.Count);
    }
}
