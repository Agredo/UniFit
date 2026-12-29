using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class SyncPage : AppPage
{
    public SyncPage(SyncPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
