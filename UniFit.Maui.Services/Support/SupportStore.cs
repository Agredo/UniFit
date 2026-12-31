#if !ANDROID
using System.Text.Json;
using Plugin.InAppBilling;
using UniFit.Services.Support;

namespace UniFit.Maui.Services.Support;

/// <summary>The App Store on iPhone, iPad and Mac, the Microsoft Store on Windows.</summary>
public sealed class SupportStore : ISupportStore
{
#if WINDOWS
    private const string IdPrefix = "";
#else
    private const string IdPrefix = "com.agredoapplication.unifit.";
#endif

    // Not before somebody opens the support page: on Apple devices this already talks to the App Store.
    private readonly Lazy<IInAppBilling> billing;

    public SupportStore() => billing = new Lazy<IInAppBilling>(Connect);

#if WINDOWS
#pragma warning disable CS0067 // The Microsoft Store has no approvals that come later.
#endif
    public event EventHandler<SupportPurchase>? Arrived;

    public StoreKind Kind { get; } = FindStore();

    public async Task<IReadOnlyList<SupportOffer>> GetOffersAsync()
    {
        var offers = new List<SupportOffer>();
        foreach (var products in SupportProduct.All.GroupBy(TypeOf))
        {
            var found = (await billing.Value.GetProductInfoAsync(products.Key, [.. products.Select(IdOf)])).ToDictionary(offer => offer.ProductId);
            foreach (var product in products)
            {
                if (found.TryGetValue(IdOf(product), out var offer))
                {
                    offers.Add(new SupportOffer(product, PriceOf(offer, product)));
                }
            }
        }

        return offers;
    }

    public async Task<(BuyResult Result, SupportPurchase? Purchase)> BuyAsync(SupportProduct product)
    {
        try
        {
            var bought = await billing.Value.PurchaseAsync(IdOf(product), TypeOf(product));
            return bought.State is PurchaseState.Deferred or PurchaseState.PaymentPending
                ? (BuyResult.Waiting, null)
                : (BuyResult.Bought, Create(product, bought));
        }
        catch (InAppBillingPurchaseException exception) when (exception.PurchaseError == PurchaseError.UserCancelled)
        {
            return (BuyResult.Cancelled, null);
        }
        catch (InAppBillingPurchaseException exception) when (exception.PurchaseError == PurchaseError.AlreadyOwned)
        {
            // A one-time purchase that was never finished. It is paid, so it counts, and has to be finished now.
            return (BuyResult.Owned, product.IsSubscription ? null : new SupportPurchase(product, null, string.Empty));
        }
    }

    public async Task<IReadOnlyList<SupportPurchase>> GetPurchasesAsync(bool asksAccount)
    {
#if WINDOWS
        List<InAppBillingPurchase> found =
        [
            .. await billing.Value.GetPurchasesAsync(ItemType.InAppPurchaseConsumable),
            .. await billing.Value.GetPurchasesAsync(ItemType.Subscription),
        ];
#else
        if (asksAccount && billing.Value is InAppBillingImplementation apple)
        {
            await apple.SyncPurchasesAsync();
        }

        // One call reports everything, whatever the type.
        List<InAppBillingPurchase> found = [.. await billing.Value.GetPurchasesAsync(ItemType.Subscription)];
#endif
        return [.. found.Select(Read).OfType<SupportPurchase>()];
    }

    public async Task FinishAsync(SupportPurchase purchase)
    {
#if WINDOWS
        if (purchase.Product.IsSubscription || billing.Value is not InAppBillingImplementation microsoft)
        {
            return;
        }

        try
        {
            // Only then can it be bought again.
            await microsoft.ConsumePurchaseAsync(IdOf(purchase.Product), 1, Guid.NewGuid());
        }
        catch (InAppBillingPurchaseException exception) when (exception.PurchaseError == PurchaseError.NotOwned)
        {
            // Finished before.
        }
#else
        await billing.Value.FinalizePurchaseAsync([purchase.Receipt]);
#endif
    }

    private static StoreKind FindStore()
    {
#if WINDOWS && DEBUG
        return StoreKind.Microsoft;
#elif WINDOWS
        return AppInfo.Current.PackagingModel == AppPackagingModel.Packaged ? StoreKind.Microsoft : StoreKind.None;
#else
        return StoreKind.Apple;
#endif
    }

    private IInAppBilling Connect()
    {
#if WINDOWS
        InAppBillingImplementation.WindowHandleProvider = () =>
            Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is MauiWinUIWindow window ? window.WindowHandle : IntPtr.Zero;
#else
        InAppBillingImplementation.FinishAllTransactions = false;
        InAppBillingImplementation.OnPurchaseComplete = purchase =>
        {
            if (Read(purchase) is { } known)
            {
                Arrived?.Invoke(this, known);
            }
        };
#endif
        var store = CrossInAppBilling.Current;

        // Otherwise a single product that is not for sale hides all the others.
        store.IgnoreInvalidProducts = true;
#if WINDOWS && DEBUG
        UseSimulator(store);
#endif
        return store;
    }

#if WINDOWS && DEBUG
    /// <summary>Started from the source code there is no package and thus no store. This one only pretends to sell.</summary>
    private static void UseSimulator(IInAppBilling store)
    {
        if (AppInfo.Current.PackagingModel == AppPackagingModel.Packaged)
        {
            return;
        }

        store.InTestingMode = true;
        foreach (var (product, price) in SupportProduct.All.Zip([1.99m, 4.99m, 9.99m, 1.99m, 19.99m]))
        {
            InAppBillingImplementation.Simulator.AddProduct(product.Id, TypeOf(product), listPrice: price);
        }
    }
#endif

    private static string IdOf(SupportProduct product) => IdPrefix + product.Id;

    private static ItemType TypeOf(SupportProduct product) => product.IsSubscription ? ItemType.Subscription : ItemType.InAppPurchaseConsumable;

    // The Microsoft Store has a second price for what a subscription costs after the first period.
    private static string PriceOf(InAppBillingProduct offer, SupportProduct product) =>
        product.IsSubscription && offer.WindowsExtras?.FormattedRecurrencePrice is { Length: > 0 } price ? price : offer.LocalizedPrice;

    private static SupportPurchase? Read(InAppBillingPurchase purchase) =>
        purchase.State is PurchaseState.Purchased or PurchaseState.Restored
        && SupportProduct.All.FirstOrDefault(product => string.Equals(IdOf(product), purchase.ProductId, StringComparison.OrdinalIgnoreCase)) is { } known
            ? Create(known, purchase)
            : null;

    private static SupportPurchase Create(SupportProduct product, InAppBillingPurchase purchase) =>
        new(product, product.IsSubscription ? EndOf(purchase) : null, purchase.TransactionIdentifier ?? string.Empty);

    private static DateTimeOffset? EndOf(InAppBillingPurchase purchase)
    {
        if (purchase.WindowsExtras?.ExpirationDateUtc is { } end)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(end, DateTimeKind.Utc));
        }

        // Apple only has it in the signed transaction.
        if (string.IsNullOrEmpty(purchase.OriginalJson))
        {
            return null;
        }

        using var transaction = JsonDocument.Parse(purchase.OriginalJson);
        return transaction.RootElement.TryGetProperty("expiresDate", out var value) && value.TryGetInt64(out var milliseconds)
            ? DateTimeOffset.FromUnixTimeMilliseconds(milliseconds)
            : null;
    }
}
#endif
