using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class EquipmentPage : AppPage
{
    public EquipmentPage(EquipmentPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
