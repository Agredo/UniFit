using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class ExercisesPage : AppPage
{
    // The figure needs to be large enough for a finger, and the list below it still has to show something.
    private const double BodyShare = .36;
    private const double SmallestBody = 160;
    private const double LargestBody = 380;

    public ExercisesPage(ExercisesPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Body.HeightRequest = Math.Clamp(height * BodyShare, SmallestBody, LargestBody);
    }
}
