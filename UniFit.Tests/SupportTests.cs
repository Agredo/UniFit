using UniFit.Services.Support;
using Xunit;

namespace UniFit.Tests;

public sealed class SupportTests
{
    private static readonly SupportProduct Small = SupportProduct.All[0];
    private static readonly SupportProduct Monthly = SupportProduct.All.First(product => product.Interval == SupportInterval.Month);

    private readonly FakeTime time = new();
    private readonly FakePreferences preferences = new();
    private readonly FakeSettings settings = new() { GoldenFigure = true };
    private readonly FakeStore store = new();
    private readonly SupportMemory memory;
    private readonly SupporterService supporter;

    public SupportTests()
    {
        memory = new SupportMemory(preferences, time);
        supporter = new SupporterService(store, memory, settings);
    }

    [Fact]
    public async Task Supporting_once_lasts()
    {
        Assert.False(supporter.IsSupporter);
        Assert.False(supporter.HasGoldenFigure);

        Assert.Equal(BuyResult.Bought, await supporter.BuyAsync(Small));

        time.Now = time.Now.AddYears(10);
        Assert.True(supporter.IsSupporter);
        Assert.True(supporter.HasGoldenFigure);
        Assert.Null(supporter.SubscribedUntil);
        Assert.Equal("support_small", Assert.Single(store.Finished));
    }

    [Fact]
    public async Task The_golden_figure_can_be_switched_off()
    {
        await supporter.BuyAsync(Small);
        settings.GoldenFigure = false;

        Assert.False(supporter.HasGoldenFigure);
        Assert.True(supporter.IsSupporter);
    }

    [Fact]
    public async Task Cancelling_changes_nothing()
    {
        store.Next = BuyResult.Cancelled;

        Assert.Equal(BuyResult.Cancelled, await supporter.BuyAsync(Small));

        Assert.False(supporter.IsSupporter);
        Assert.Empty(store.Finished);
    }

    [Fact]
    public async Task A_subscription_ends_when_the_store_no_longer_has_it()
    {
        store.Until = time.Now.AddDays(30);
        await supporter.BuyAsync(Monthly);
        Assert.Equal(store.Until, supporter.SubscribedUntil);

        // Renewed.
        time.Now = time.Now.AddDays(31);
        store.Owned = [new SupportPurchase(Monthly, time.Now.AddDays(29), "2")];
        await supporter.CatchUpAsync();
        Assert.Equal(time.Now.AddDays(29), supporter.SubscribedUntil);

        // Cancelled.
        time.Now = time.Now.AddDays(30);
        store.Owned = [];
        await supporter.CatchUpAsync();
        Assert.False(supporter.IsSupporter);
        Assert.Null(supporter.SubscribedUntil);
    }

    [Fact]
    public async Task Without_a_connection_the_badge_stays_for_a_few_days()
    {
        store.Until = time.Now.AddDays(30);
        await supporter.BuyAsync(Monthly);
        store.IsOffline = true;

        time.Now = time.Now.AddDays(33);
        await supporter.CatchUpAsync();
        Assert.True(supporter.IsSupporter);

        time.Now = time.Now.AddDays(5);
        await supporter.CatchUpAsync();
        Assert.False(supporter.IsSupporter);
    }

    [Fact]
    public async Task The_start_of_the_app_only_asks_the_store_when_something_is_open()
    {
        await supporter.CatchUpAsync();
        await supporter.BuyAsync(Small);
        await supporter.CatchUpAsync();
        store.Until = time.Now.AddDays(30);
        await supporter.BuyAsync(Monthly);
        await supporter.CatchUpAsync();
        Assert.Equal(0, store.Looks);

        time.Now = time.Now.AddDays(31);
        await supporter.CatchUpAsync();
        Assert.Equal(1, store.Looks);
    }

    [Fact]
    public async Task An_approval_that_comes_later_counts()
    {
        store.Next = BuyResult.Waiting;
        Assert.Equal(BuyResult.Waiting, await supporter.BuyAsync(Small));
        Assert.False(supporter.IsSupporter);

        // The app was closed when it came.
        store.Owned = [new SupportPurchase(Small, null, "7")];
        await supporter.CatchUpAsync();
        Assert.True(supporter.IsSupporter);
        Assert.False(memory.IsWaiting);
        Assert.Equal("support_small", Assert.Single(store.Finished));
    }

    [Fact]
    public async Task An_approval_while_the_app_is_open_counts_at_once()
    {
        store.Next = BuyResult.Waiting;
        await supporter.BuyAsync(Small);

        store.Approve(new SupportPurchase(Small, null, "7"));

        Assert.True(supporter.IsSupporter);
        Assert.Equal("support_small", Assert.Single(store.Finished));
    }

    [Fact]
    public async Task A_purchase_counts_even_if_the_store_does_not_let_it_finish()
    {
        store.FailsToFinish = true;

        await supporter.BuyAsync(Small);

        Assert.True(supporter.IsSupporter);
    }

    [Fact]
    public async Task What_the_account_already_has_counts()
    {
        store.Next = BuyResult.Owned;
        store.Owned = [new SupportPurchase(Monthly, time.Now.AddDays(12), "3")];

        Assert.Equal(BuyResult.Owned, await supporter.BuyAsync(Monthly));

        Assert.Equal(time.Now.AddDays(12), supporter.SubscribedUntil);
    }

    [Fact]
    public async Task Restoring_says_whether_it_found_something()
    {
        Assert.False(await supporter.RefreshAsync(asksAccount: true));

        store.Owned = [new SupportPurchase(Monthly, time.Now.AddDays(12), "3")];
        Assert.True(await supporter.RefreshAsync(asksAccount: true));
        Assert.True(supporter.IsSupporter);
    }

    [Fact]
    public async Task Another_device_only_adds_support()
    {
        store.Until = time.Now.AddDays(30);
        await supporter.BuyAsync(Monthly);
        var other = new SupportMemory(new FakePreferences(), time);
        other.Add(new SupportPurchase(Small, null, "1"));

        var (here, there) = (memory.Read(), other.Read());
        memory.Take(there);
        other.Take(here);
        memory.Take(null);

        Assert.Equal(memory.Read(), other.Read());
        Assert.True(memory.HasSupportedOnce);
        Assert.Equal(store.Until, other.SubscribedUntil);
    }

    private sealed class FakeStore : ISupportStore
    {
        public event EventHandler<SupportPurchase>? Arrived;

        public StoreKind Kind => StoreKind.Apple;
        public BuyResult Next { get; set; } = BuyResult.Bought;
        public DateTimeOffset? Until { get; set; }
        public IReadOnlyList<SupportPurchase> Owned { get; set; } = [];
        public bool IsOffline { get; set; }
        public bool FailsToFinish { get; set; }
        public int Looks { get; private set; }
        public List<string> Finished { get; } = [];

        public void Approve(SupportPurchase purchase) => Arrived?.Invoke(this, purchase);

        public Task<IReadOnlyList<SupportOffer>> GetOffersAsync() => throw new NotSupportedException();

        public Task<(BuyResult Result, SupportPurchase? Purchase)> BuyAsync(SupportProduct product) =>
            Task.FromResult((Next, Next == BuyResult.Bought ? new SupportPurchase(product, product.IsSubscription ? Until : null, "1") : null));

        public Task<IReadOnlyList<SupportPurchase>> GetPurchasesAsync(bool asksAccount)
        {
            Looks++;
            return IsOffline ? throw new InvalidOperationException("Offline") : Task.FromResult(Owned);
        }

        public Task FinishAsync(SupportPurchase purchase)
        {
            if (FailsToFinish)
            {
                throw new InvalidOperationException("Not now");
            }

            Finished.Add(purchase.Product.Id);
            return Task.CompletedTask;
        }
    }
}
