using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class SupportPage : AppPage
{
    public SupportPage(SupportPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
