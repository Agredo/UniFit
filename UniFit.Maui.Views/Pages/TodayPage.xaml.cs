using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class TodayPage : AppPage
{
    public TodayPage(TodayPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
