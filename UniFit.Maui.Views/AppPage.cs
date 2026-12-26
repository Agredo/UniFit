using UniFit.ViewModels;

namespace UniFit.Maui.Views;

/// <summary>Forwards the page lifecycle to the view model.</summary>
public class AppPage : ContentPage
{
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PageViewModel viewModel)
        {
            await viewModel.AppearingAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        (BindingContext as PageViewModel)?.Disappearing();
    }
}
