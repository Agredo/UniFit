using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class RemindersPage : AppPage
{
    public RemindersPage(RemindersPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
