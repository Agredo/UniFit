using AgredoApplication.MVVM.Services.Abstractions.Application;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Licenses;
using UniFit.Services.Licenses;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class LicensePageViewModel : PageViewModel
{
    private readonly IBrowser browser;

    public LicensePageViewModel(ILicenseService licenses, IBrowser browser, INavigationService navigation)
    {
        this.browser = browser;
        License = licenses.Find(navigation.GetId());
        Text = licenses.TextOf(License);
    }

    public SoftwareLicense License { get; }

    public IReadOnlyList<string> Text { get; }

    [RelayCommand]
    private Task OpenWebsiteAsync() => browser.OpenExternalAsync(new Uri(License.Url));
}
