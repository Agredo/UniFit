using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class WorkoutPage : AppPage
{
    private readonly WorkoutPageViewModel viewModel;

    public WorkoutPage(WorkoutPageViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <summary>The hardware back button asks before it throws a running workout away.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (viewModel.CloseCommand.CanExecute(null))
        {
            viewModel.CloseCommand.Execute(null);
        }

        return true;
    }
}
