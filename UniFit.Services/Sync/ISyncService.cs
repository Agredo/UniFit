using AgredoApplication.Nearby;
using UniFit.Data.Sharing;
using UniFit.Data.Sync;
using UniFit.Services.Sharing;

namespace UniFit.Services.Sync;

/// <summary>What changed on this device.</summary>
public sealed record SyncResult(int Added, int Changed, int Removed, bool HasNewSettings = false)
{
    public bool IsEmpty => Added + Changed + Removed == 0 && !HasNewSettings;
}

/// <summary>Another device has just synced with this one.</summary>
public sealed record SyncReceived(string DeviceName, SyncResult Result);

public sealed class SyncException(SyncAnswer answer) : Exception(answer.ToString())
{
    public SyncAnswer Answer { get; } = answer;
}

/// <summary>
/// Whoever answers for the person at this device. The tokens are cancelled when the other device is gone; a yes no
/// longer counts then.
/// </summary>
public interface ISyncQuestions
{
    /// <summary>Whether both devices show the same number.</summary>
    Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation);

    /// <summary>
    /// Whether the other device may do this. A device can belong to a friend who only got a plan once, so being paired
    /// is not enough. The mode is seen from the other device.
    /// </summary>
    Task<bool> ConfirmSyncAsync(string deviceName, SyncMode mode, SyncParts parts, CancellationToken cancellation);

    Task<bool> ConfirmShareAsync(string deviceName, SharedContent content, CancellationToken cancellation);
}

/// <summary>Exchanges data with other devices in the same network, without the internet.</summary>
public interface ISyncService
{
    /// <summary>Raised when the devices or the problem changed.</summary>
    event EventHandler? DevicesChanged;

    event EventHandler<SyncReceived>? Received;

    /// <summary>Something shared was added.</summary>
    event EventHandler<ImportResult>? ShareReceived;

    IReadOnlyList<NearbyDevice> Devices { get; }

    /// <summary>Why no devices are found, or null.</summary>
    NearbyError? Problem { get; }

    /// <summary>While it is null every request is refused.</summary>
    ISyncQuestions? Questions { get; set; }

    /// <summary>Call it on the UI thread: the questions and events come back there.</summary>
    Task StartAsync();

    Task StopAsync();

    /// <summary>The app goes to the background. Does nothing unless it was started.</summary>
    Task PauseAsync();

    Task ResumeAsync();

    /// <exception cref="NearbyException" />
    Task PairAsync(NearbyDevice device);

    Task ForgetAsync(NearbyDevice device);

    /// <summary>The person at the other device has to agree.</summary>
    /// <returns>What changed here. Empty for <see cref="SyncMode.ReplaceThere"/>.</returns>
    /// <exception cref="NearbyException">The connection failed.</exception>
    /// <exception cref="SyncException">The other device did not accept it, or the data does not fit.</exception>
    Task<SyncResult> SyncAsync(NearbyDevice device, SyncMode mode, SyncParts parts, CancellationToken cancellation = default);

    /// <summary>Gives single things to the other device, which adds them.</summary>
    /// <exception cref="NearbyException">The connection failed.</exception>
    /// <exception cref="SyncException">The other device did not accept it.</exception>
    Task ShareAsync(NearbyDevice device, SharedContent content, CancellationToken cancellation = default);
}
