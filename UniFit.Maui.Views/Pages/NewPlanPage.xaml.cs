using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class NewPlanPage : AppPage
{
    public NewPlanPage(NewPlanPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
