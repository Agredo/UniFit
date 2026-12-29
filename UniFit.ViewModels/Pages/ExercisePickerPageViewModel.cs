using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

/// <summary>The exercise list, but a tap chooses instead of opening the details.</summary>
public sealed class ExercisePickerPageViewModel(ICatalogPresenter catalog, INavigationService navigation, IExercisePicker picker)
    : ExercisesPageViewModel(catalog, navigation)
{
    private readonly HashSet<string>? candidates = picker.IsForGoal ? catalog.GoalCandidates().Select(card => card.Id).ToHashSet() : null;
    private bool isLooking;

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
