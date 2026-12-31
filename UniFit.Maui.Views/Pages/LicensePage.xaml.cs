using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class LicensePage : AppPage
{
    public LicensePage(LicensePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
