using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class ProfilePage : AppPage
{
    public ProfilePage(ProfilePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
