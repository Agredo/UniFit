using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class PlanDetailPage : AppPage
{
    public PlanDetailPage(PlanDetailPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
