using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class PlanEditorPage : AppPage
{
    public PlanEditorPage(PlanEditorPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        // Going back asks first when there is something to lose.
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = viewModel.LeaveCommand });
    }

    /// <summary>The back button of Android asks the same as the one at the top.</summary>
    protected override bool OnBackButtonPressed()
    {
        ((PlanEditorPageViewModel)BindingContext).LeaveCommand.Execute(null);
        return true;
    }
}
