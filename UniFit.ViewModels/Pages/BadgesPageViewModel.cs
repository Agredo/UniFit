using CommunityToolkit.Mvvm.ComponentModel;
using UniFit.Services.Presentation;

namespace UniFit.ViewModels.Pages;

public partial class BadgesPageViewModel(IProgressPresenter presenter) : PageViewModel
{
    [ObservableProperty]
    private IReadOnlyList<BadgeCard> badges = [];

    public override async Task AppearingAsync() => Badges = await presenter.GetBadgesAsync();
}
