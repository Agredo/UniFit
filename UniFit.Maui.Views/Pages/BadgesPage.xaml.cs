using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class BadgesPage : AppPage
{
    public BadgesPage(BadgesPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
