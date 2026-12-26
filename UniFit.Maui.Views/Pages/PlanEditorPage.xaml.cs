using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class PlanEditorPage : AppPage
{
    public PlanEditorPage(PlanEditorPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
