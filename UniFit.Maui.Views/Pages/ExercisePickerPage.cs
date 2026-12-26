using UniFit.Maui.Views.Localization;
using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

/// <summary>The exercise list with another title; choosing is handled by the view model.</summary>
public sealed class ExercisePickerPage : ExercisesPage
{
    public ExercisePickerPage(ExercisePickerPageViewModel viewModel)
        : base(viewModel)
    {
        SetBinding(TitleProperty, new Binding(nameof(TranslatedText.Value), source: Translations.Get("Editor_AddExercise")));
    }
}
