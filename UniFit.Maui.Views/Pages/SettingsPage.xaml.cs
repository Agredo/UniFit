using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class SettingsPage : AppPage
{
    public SettingsPage(SettingsPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
