using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Licenses;
using UniFit.Services.Licenses;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class LicensesPageViewModel(ILicenseService licenses, INavigationService navigation) : PageViewModel
{
    public IReadOnlyList<SoftwareLicense> Licenses { get; } = licenses.For(LicenseService.ThisPlatform);

    [RelayCommand]
    private Task ShowAsync(SoftwareLicense license) => navigation.GoToAsync(Routes.License, license.Name);
}
