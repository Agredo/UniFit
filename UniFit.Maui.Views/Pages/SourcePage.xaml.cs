using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class SourcePage : AppPage
{
    public SourcePage(SourcePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
