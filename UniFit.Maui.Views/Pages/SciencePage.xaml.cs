using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class SciencePage : AppPage
{
    public SciencePage(SciencePageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
