using AgredoApplication.Nearby;
using UniFit.Data.Sync;

namespace UniFit.Services.Sync;

/// <summary>What changed on this device.</summary>
public sealed record SyncResult(int Added, int Changed, int Removed)
{
    public bool IsEmpty => Added + Changed + Removed == 0;
}

/// <summary>Another device has just synced with this one.</summary>
public sealed record SyncReceived(string DeviceName, SyncResult Result);

public sealed class SyncException(SyncAnswer answer) : Exception(answer.ToString())
{
    public SyncAnswer Answer { get; } = answer;
}

/// <summary>Exchanges the training data with other devices of the user in the same network, without the internet.</summary>
public interface ISyncService
{
    /// <summary>Raised when the devices or the problem changed.</summary>
    event EventHandler? DevicesChanged;

    event EventHandler<SyncReceived>? Received;

    IReadOnlyList<NearbyDevice> Devices { get; }

    /// <summary>Why no devices are found, or null.</summary>
    NearbyError? Problem { get; }

    /// <summary>Asks whether both devices show the same number. While it is null nobody can pair.</summary>
    ConfirmPairing? PairingRequested { get; set; }

    /// <summary>
    /// Asks whether the named device may replace all data here. While it is null it may not. The token is cancelled
    /// when the other device is gone; a yes no longer counts then.
    /// </summary>
    Func<string, CancellationToken, Task<bool>>? ReplaceRequested { get; set; }

    /// <summary>Call it on the UI thread: the questions and events come back there.</summary>
    Task StartAsync();

    Task StopAsync();

    /// <summary>The app goes to the background. Does nothing unless it was started.</summary>
    Task PauseAsync();

    Task ResumeAsync();

    /// <exception cref="NearbyException" />
    Task PairAsync(NearbyDevice device);

    Task ForgetAsync(NearbyDevice device);

    /// <returns>What changed here. Empty for <see cref="SyncMode.ReplaceThere"/>.</returns>
    /// <exception cref="NearbyException">The connection failed.</exception>
    /// <exception cref="SyncException">The other device did not accept it, or the data does not fit.</exception>
    Task<SyncResult> SyncAsync(NearbyDevice device, SyncMode mode, CancellationToken cancellation = default);
}
