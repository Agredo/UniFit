using System.ComponentModel;
using UniFit.ViewModels.Pages;

namespace UniFit.Maui.Views.Pages;

public partial class PlanDetailPage : AppPage
{
    private readonly PlanDetailPageViewModel viewModel;

    public PlanDetailPage(PlanDetailPageViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnChanged;
        UpdateToolbar();
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PlanDetailPageViewModel.IsOwn))
        {
            UpdateToolbar();
        }
    }

    // A toolbar item cannot be hidden. The built-in plans are on every device, so there is nothing to share.
    private void UpdateToolbar()
    {
        if (!viewModel.IsOwn)
        {
            ToolbarItems.Remove(ShareItem);
        }
        else if (!ToolbarItems.Contains(ShareItem))
        {
            ToolbarItems.Add(ShareItem);
        }
    }
}
