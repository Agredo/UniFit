using System.Globalization;
using AgredoApplication.MVVM.Services.Abstractions.Storage;
using UniFit.Data.Backup;

namespace UniFit.Services.Support;

/// <summary>
/// What this device knows about purchases. Stores forget one-time purchases of this kind once they are finished, so
/// it also goes into backups and to other devices.
/// </summary>
public sealed class SupportMemory(IPreferences preferences, TimeProvider time)
{
    private const string Container = "UniFit.Support";
    private const string OnceKey = "UniFit.Support.Once";
    private const string UntilKey = "UniFit.Support.Until";
    private const string WaitingKey = "UniFit.Support.Waiting";

    // A renewal the app has not heard of yet, because the device was offline.
    private static readonly TimeSpan Grace = TimeSpan.FromDays(7);

    public bool HasSupportedOnce
    {
        get => preferences.Get(OnceKey, false, Container);
        private set => preferences.Set(OnceKey, value, Container);
    }

    public DateTimeOffset? SubscribedUntil
    {
        get => long.TryParse(preferences.Get(UntilKey, string.Empty, Container), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? DateTimeOffset.FromUnixTimeMilliseconds(value)
            : null;
        private set => preferences.Set(UntilKey, value?.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture) ?? string.Empty, Container);
    }

    /// <summary>A purchase needs somebody's approval.</summary>
    public bool IsWaiting
    {
        get => preferences.Get(WaitingKey, false, Container);
        set => preferences.Set(WaitingKey, value, Container);
    }

    public bool IsSupporter => HasSupportedOnce || (SubscribedUntil is { } until && until + Grace > time.GetUtcNow());

    /// <summary>The paid period is over, so only the store knows whether there is a new one.</summary>
    public bool HasRunOut => SubscribedUntil <= time.GetUtcNow();

    public void Add(SupportPurchase purchase)
    {
        if (purchase.Product.IsSubscription)
        {
            Extend(purchase.Until ?? time.GetUtcNow() + Grace);
        }
        else
        {
            HasSupportedOnce = true;
        }
    }

    public void EndSubscription() => SubscribedUntil = null;

    public BackupSupport Read() => new() { Once = HasSupportedOnce ? true : null, Until = SubscribedUntil };

    /// <summary>Only ever adds something: the other side may know less.</summary>
    public void Take(BackupSupport? other)
    {
        if (other?.Once == true)
        {
            HasSupportedOnce = true;
        }

        if (other?.Until is { } until)
        {
            Extend(until);
        }
    }

    private void Extend(DateTimeOffset until)
    {
        if (SubscribedUntil is not { } known || until > known)
        {
            SubscribedUntil = until;
        }
    }
}
