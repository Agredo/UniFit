namespace UniFit.Services.Support;

public enum StoreKind
{
    /// <summary>Nothing can be bought here, for example because the app did not come from a store.</summary>
    None,
    Apple,
    Microsoft,
}

/// <param name="Product">What it is.</param>
/// <param name="Price">Formatted by the store, in the currency of the user.</param>
public sealed record SupportOffer(SupportProduct Product, string Price);

/// <param name="Product">What was bought.</param>
/// <param name="Until">The end of the paid period. Null for a one-time purchase, or if the store does not say.</param>
/// <param name="Receipt">How the store refers to it.</param>
public sealed record SupportPurchase(SupportProduct Product, DateTimeOffset? Until, string Receipt);

public enum BuyResult
{
    Bought,

    /// <summary>The store account has it already.</summary>
    Owned,

    /// <summary>Somebody else has to approve it first, for example a parent.</summary>
    Waiting,
    Cancelled,
}

/// <summary>The store the app came from. Calls fail with an exception if it does not answer.</summary>
public interface ISupportStore
{
    /// <summary>A purchase was completed outside of <see cref="BuyAsync"/>, for example approved by a parent.</summary>
    event EventHandler<SupportPurchase>? Arrived;

    StoreKind Kind { get; }

    /// <summary>Only what the store really offers at the moment.</summary>
    Task<IReadOnlyList<SupportOffer>> GetOffersAsync();

    Task<(BuyResult Result, SupportPurchase? Purchase)> BuyAsync(SupportProduct product);

    /// <summary>Running subscriptions, and one-time purchases nobody has called <see cref="FinishAsync"/> for.</summary>
    /// <param name="asksAccount">Looks at the store account again. That may ask the user to sign in.</param>
    Task<IReadOnlyList<SupportPurchase>> GetPurchasesAsync(bool asksAccount);

    /// <summary>Tells the store that the purchase has been stored here. Until then it keeps reporting it.</summary>
    Task FinishAsync(SupportPurchase purchase);
}

/// <summary>For devices without a store.</summary>
public sealed class NoSupportStore : ISupportStore
{
    public event EventHandler<SupportPurchase>? Arrived
    {
        add { }
        remove { }
    }

    public StoreKind Kind => StoreKind.None;

    public Task<IReadOnlyList<SupportOffer>> GetOffersAsync() => Task.FromResult<IReadOnlyList<SupportOffer>>([]);

    public Task<(BuyResult Result, SupportPurchase? Purchase)> BuyAsync(SupportProduct product) => Task.FromResult<(BuyResult, SupportPurchase?)>((BuyResult.Cancelled, null));

    public Task<IReadOnlyList<SupportPurchase>> GetPurchasesAsync(bool asksAccount) => Task.FromResult<IReadOnlyList<SupportPurchase>>([]);

    public Task FinishAsync(SupportPurchase purchase) => Task.CompletedTask;
}
