namespace UniFit.Services.Support;

/// <summary>
/// Voluntary support through the store. Nothing in the app depends on it except the thank-you: a badge in the profile
/// and a golden figure.
/// </summary>
public interface ISupporterService
{
    /// <summary>Whether something can be bought on this device.</summary>
    StoreKind Store { get; }

    bool IsSupporter { get; }

    /// <summary>The end of the paid period of a subscription.</summary>
    DateTimeOffset? SubscribedUntil { get; }

    /// <summary>A supporter who has not switched it off.</summary>
    bool HasGoldenFigure { get; }

    Task<IReadOnlyList<SupportOffer>> GetOffersAsync();

    Task<BuyResult> BuyAsync(SupportProduct product);

    /// <summary>Looks for purchases this device does not know yet.</summary>
    /// <param name="asksAccount">For the restore button: may ask the user to sign in.</param>
    /// <returns>Whether there were any.</returns>
    Task<bool> RefreshAsync(bool asksAccount = false);

    /// <summary>For the start of the app. Only asks the store if something is still open, and never fails.</summary>
    Task CatchUpAsync();
}
