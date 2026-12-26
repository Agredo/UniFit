using AgredoApplication.MVVM.Services.Abstractions.Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Presentation;

namespace UniFit.ViewModels.Pages;

public partial class SciencePageViewModel(ICatalogPresenter catalog, IBrowser browser) : PageViewModel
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
}
