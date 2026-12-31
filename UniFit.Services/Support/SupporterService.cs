using System.Diagnostics;
using UniFit.Services.Settings;

namespace UniFit.Services.Support;

public sealed class SupporterService : ISupporterService
{
    private readonly ISupportStore store;
    private readonly SupportMemory memory;
    private readonly IAppSettings settings;

    public SupporterService(ISupportStore store, SupportMemory memory, IAppSettings settings)
    {
        this.store = store;
        this.memory = memory;
        this.settings = settings;
        store.Arrived += async (_, purchase) => await TakeAsync(purchase);
    }

    public StoreKind Store => store.Kind;

    public bool IsSupporter => memory.IsSupporter;

    public DateTimeOffset? SubscribedUntil => memory.SubscribedUntil;

    public bool HasGoldenFigure => memory.IsSupporter && settings.GoldenFigure;

    public Task<IReadOnlyList<SupportOffer>> GetOffersAsync() => store.GetOffersAsync();

    public async Task<BuyResult> BuyAsync(SupportProduct product)
    {
        var (result, purchase) = await store.BuyAsync(product);
        if (result == BuyResult.Waiting)
        {
            memory.IsWaiting = true;
        }

        if (purchase is not null)
        {
            await TakeAsync(purchase);
        }

        if (result == BuyResult.Owned)
        {
            await RefreshAsync();
        }

        return result;
    }

    public async Task<bool> RefreshAsync(bool asksAccount = false)
    {
        var purchases = await store.GetPurchasesAsync(asksAccount);
        foreach (var purchase in purchases)
        {
            await TakeAsync(purchase);
        }

        if (memory.HasRunOut && !purchases.Any(purchase => purchase.Product.IsSubscription))
        {
            memory.EndSubscription();
        }

        return purchases.Count > 0;
    }

    public async Task CatchUpAsync()
    {
        if (store.Kind == StoreKind.None || !(memory.IsWaiting || memory.HasRunOut))
        {
            return;
        }

        try
        {
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"The store does not answer: {exception}");
        }
    }

    private async Task TakeAsync(SupportPurchase purchase)
    {
        // In this order: a purchase that is finished but not stored would be lost.
        memory.Add(purchase);
        memory.IsWaiting = false;
        try
        {
            await store.FinishAsync(purchase);
        }
        catch (Exception exception)
        {
            // The store keeps reporting it, so the next look finishes it.
            Debug.WriteLine($"The purchase could not be finished: {exception}");
        }
    }
}
