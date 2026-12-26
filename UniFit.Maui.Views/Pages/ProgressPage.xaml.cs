using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class ProgressPage : AppPage
{
    public ProgressPage(ProgressPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
