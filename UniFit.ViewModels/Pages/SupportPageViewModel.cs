using AgredoApplication.MVVM.Services.Abstractions.Application;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Localization;
using UniFit.Services.Settings;
using UniFit.Services.Support;

namespace UniFit.ViewModels.Pages;

public sealed record SupportOfferRow(SupportProduct Product, string Text);

public partial class SupportPageViewModel(
    ISupporterService supporter,
    IAppSettings settings,
    ILocalizationService localization,
    IDialogService dialogs,
    IBrowser browser) : PageViewModel
{
    private const string PrivacyUrl = "https://github.com/Agredo/UniFit/blob/main/docs/privacy-policy.md";
    private const string AppleTermsUrl = "https://www.apple.com/legal/internet-services/itunes/dev/stdeula/";
    private const string AppleSubscriptionsUrl = "https://apps.apple.com/account/subscriptions";
    private const string MicrosoftSubscriptionsUrl = "https://account.microsoft.com/services";

    /// <summary>Without a store the page only has the thank-you.</summary>
    public bool HasStore => supporter.Store != StoreKind.None;

    /// <summary>Apple wants its terms next to every subscription.</summary>
    public bool HasTerms => supporter.Store == StoreKind.Apple;

    public bool IsSupporter => supporter.IsSupporter;

    public string? SubscriptionText => supporter.SubscribedUntil is { } until ? localization.Format("Support_PaidUntil", until.LocalDateTime) : null;

    public bool HasSubscription => supporter.SubscribedUntil is not null;

    [ObservableProperty]
    private IReadOnlyList<SupportOfferRow> onceOffers = [];

    [ObservableProperty]
    private IReadOnlyList<SupportOfferRow> subscriptionOffers = [];

    [ObservableProperty]
    private bool hasOnceOffers;

    [ObservableProperty]
    private bool hasSubscriptionOffers;

    [ObservableProperty]
    private bool isLoading;

    /// <summary>The store shows nothing at the moment.</summary>
    [ObservableProperty]
    private bool isUnavailable;

    /// <summary>One thing at a time: stores fail when a second purchase starts before the first has ended.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BuyCommand), nameof(RestoreCommand))]
    private bool isBusy;

    [ObservableProperty]
    private bool goldenFigure;

    public override async Task AppearingAsync()
    {
        GoldenFigure = settings.GoldenFigure;
        ShowState();
        if (HasStore && !HasOnceOffers && !HasSubscriptionOffers)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        IsUnavailable = false;
        try
        {
            var offers = await supporter.GetOffersAsync();
            OnceOffers = [.. offers.Where(offer => !offer.Product.IsSubscription).Select(Row)];
            SubscriptionOffers = [.. offers.Where(offer => offer.Product.IsSubscription).Select(Row)];

            // Also finishes what an earlier start of the app could not.
            await supporter.RefreshAsync();
        }
        catch (Exception)
        {
            // Offline, signed out, not for sale in this country: the page says the same for all of them.
        }

        HasOnceOffers = OnceOffers.Count > 0;
        HasSubscriptionOffers = SubscriptionOffers.Count > 0;
        IsUnavailable = !HasOnceOffers && !HasSubscriptionOffers;
        IsLoading = false;
        ShowState();
    }

    [RelayCommand(CanExecute = nameof(CanAsk))]
    private Task BuyAsync(SupportOfferRow offer) => RunAsync(async () =>
    {
        switch (await supporter.BuyAsync(offer.Product))
        {
            case BuyResult.Bought:
                await TellAsync("Support_ThanksTitle", localization["Support_ThanksDialog"]);
                break;
            case BuyResult.Owned:
                await TellAsync("Support_OwnedTitle", localization["Support_OwnedText"]);
                break;
            case BuyResult.Waiting:
                await TellAsync("Support_WaitingTitle", localization["Support_WaitingText"]);
                break;
        }
    });

    [RelayCommand(CanExecute = nameof(CanAsk))]
    private Task RestoreAsync() => RunAsync(async () =>
    {
        if (await supporter.RefreshAsync(asksAccount: true))
        {
            await TellAsync("Support_RestoredTitle", localization["Support_OwnedText"]);
        }
        else
        {
            await TellAsync("Support_NothingTitle", localization["Support_NothingText"]);
        }
    });

    [RelayCommand]
    private Task ManageAsync() => OpenAsync(supporter.Store == StoreKind.Apple ? AppleSubscriptionsUrl : MicrosoftSubscriptionsUrl);

    [RelayCommand]
    private Task ShowPrivacyAsync() => OpenAsync(PrivacyUrl);

    [RelayCommand]
    private Task ShowTermsAsync() => OpenAsync(AppleTermsUrl);

    private bool CanAsk() => !IsBusy;

    private async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            await TellAsync("Support_FailedTitle", localization.Format("Support_FailedText", exception.Message));
        }
        finally
        {
            IsBusy = false;
            ShowState();
        }
    }

    private SupportOfferRow Row(SupportOffer offer) => new(offer.Product, localization.Format($"Support_Offer_{offer.Product.Id}", offer.Price));

    private void ShowState()
    {
        OnPropertyChanged(nameof(IsSupporter));
        OnPropertyChanged(nameof(SubscriptionText));
        OnPropertyChanged(nameof(HasSubscription));
    }

    private Task OpenAsync(string url) => browser.OpenExternalAsync(new Uri(url));

    private Task TellAsync(string title, string text) => dialogs.AlertAsync(localization[title], text, localization["Common_Close"]);

    partial void OnGoldenFigureChanged(bool value) => settings.GoldenFigure = value;
}
