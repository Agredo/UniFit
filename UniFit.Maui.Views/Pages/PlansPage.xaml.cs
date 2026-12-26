using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class PlansPage : AppPage
{
    public PlansPage(PlansPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
