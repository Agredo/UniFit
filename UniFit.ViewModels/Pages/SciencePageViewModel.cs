using AgredoApplication.MVVM.Services.Abstractions.Application;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class SciencePageViewModel(ICatalogPresenter catalog, IBrowser browser, INavigationService navigation) : PageViewModel
{
    [ObservableProperty]
    private IReadOnlyList<SourceCard> sources = [];

    public override Task AppearingAsync()
    {
        Sources = catalog.Sources();
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task OpenAsync(SourceCard source) => browser.OpenExternalAsync(new Uri(source.Url));

    [RelayCommand]
    private Task ShowAsync(SourceCard source) => navigation.GoToAsync(Routes.Source, source.Id);
}
