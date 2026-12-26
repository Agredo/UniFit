using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class ExercisesPage : AppPage
{
    public ExercisesPage(ExercisesPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
