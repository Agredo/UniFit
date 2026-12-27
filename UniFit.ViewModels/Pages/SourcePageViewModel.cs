using AgredoApplication.MVVM.Services.Abstractions.Application;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class SourcePageViewModel(IGuidePresenter guides, IBrowser browser, INavigationService navigation) : PageViewModel
{
    public SourceDetail Detail { get; } = guides.Source(navigation.GetId());

    [RelayCommand]
    private Task OpenAsync() => browser.OpenExternalAsync(new Uri(Detail.Card.Url));

    [RelayCommand]
    private Task ShowExerciseAsync(ExerciseCard exercise) => navigation.GoToAsync(Routes.ExerciseDetail, exercise.Id);
}
