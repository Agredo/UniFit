using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class PlanEditorPage : AppPage
{
    private static readonly TimeSpan UntilLaidOut = TimeSpan.FromMilliseconds(500);

    private bool showsSuggestions;

    public PlanEditorPage(PlanEditorPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        showsSuggestions = viewModel.StartsWithSuggestions;

        // Going back asks first when there is something to lose.
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = viewModel.LeaveCommand });
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (showsSuggestions)
        {
            // They stand below all exercises, which only get their size now.
            showsSuggestions = false;
            Dispatcher.DispatchDelayed(UntilLaidOut, async () => await Scroller.ScrollToAsync(Gaps, ScrollToPosition.Start, animated: true));
        }
    }

    /// <summary>The back button of Android asks the same as the one at the top.</summary>
    protected override bool OnBackButtonPressed()
    {
        ((PlanEditorPageViewModel)BindingContext).LeaveCommand.Execute(null);
        return true;
    }
}
