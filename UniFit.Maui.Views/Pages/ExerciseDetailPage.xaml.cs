using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class ExerciseDetailPage : AppPage
{
    public ExerciseDetailPage(ExerciseDetailPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
