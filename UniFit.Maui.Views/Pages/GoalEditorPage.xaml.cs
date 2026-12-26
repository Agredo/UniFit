using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class GoalEditorPage : AppPage
{
    public GoalEditorPage(GoalEditorPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
