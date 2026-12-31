using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using UniFit.Models.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Settings;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

/// <summary>The exercise list, but a tap chooses instead of opening the details.</summary>
public sealed class ExercisePickerPageViewModel : ExercisesPageViewModel
{
    private readonly IExercisePicker picker;
    private readonly HashSet<string>? candidates;
    private bool isLooking;

    public ExercisePickerPageViewModel(ICatalogPresenter catalog, INavigationService navigation, IExercisePicker picker, ILocalizationService localization, IFigureSupport figures, IAppSettings settings)
        : base(catalog, navigation, localization, figures, settings)
    {
        this.picker = picker;
        candidates = picker.IsForGoal ? catalog.GoalCandidates().Select(card => card.Id).ToHashSet() : null;
        Muscles = picker.Muscles;
    }

    public override bool HasDetailsButton => true;

    public override Task AppearingAsync()
    {
        isLooking = false;
        return base.AppearingAsync();
    }

    // Leaving without a choice also has to answer the page that is waiting. Looking at the details is not leaving.
    public override void Disappearing()
    {
        if (!isLooking)
        {
            picker.Complete(null);
        }
    }

    protected override Task<IReadOnlyList<Muscle>> FindMissingAsync() => Task.FromResult(picker.Missing);

    protected override IReadOnlyList<ExerciseCard> Select(IReadOnlyList<ExerciseCard> cards) =>
        candidates is null ? cards : cards.Where(card => candidates.Contains(card.Id)).ToList();

    protected override Task OnShowDetailsAsync(ExerciseCard card)
    {
        isLooking = true;
        return base.OnShowDetailsAsync(card);
    }

    protected override Task OnOpenAsync(ExerciseCard card)
    {
        picker.Complete(card.Id);
        return Navigation.NavigateBack();
    }
}
