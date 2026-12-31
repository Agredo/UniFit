using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class LicensesPage : AppPage
{
    public LicensesPage(LicensesPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
