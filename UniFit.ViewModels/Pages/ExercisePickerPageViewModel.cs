using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

/// <summary>The exercise list, but a tap chooses instead of opening the details.</summary>
public sealed class ExercisePickerPageViewModel(ICatalogPresenter catalog, INavigationService navigation, IExercisePicker picker)
    : ExercisesPageViewModel(catalog, navigation)
{
    // Leaving without a choice also has to answer the page that is waiting.
    public override void Disappearing() => picker.Complete(null);

    protected override Task OnOpenAsync(ExerciseCard card)
    {
        picker.Complete(card.Id);
        return Navigation.NavigateBack();
    }
}
