using System.Diagnostics;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Nearby;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Data.Sync;
using UniFit.Services.Localization;
using UniFit.Services.Sync;

namespace UniFit.ViewModels.Pages;

public sealed record SyncDeviceRow(NearbyDevice Device, string State)
{
    public string Name => Device.Name;
    public bool IsPaired => Device.IsPaired;
    public bool IsNew => !Device.IsPaired;
}

/// <summary>This device is visible to others only while the page is open.</summary>
public partial class SyncPageViewModel(ISyncService sync, IDialogService dialogs, ILocalizationService localization) : PageViewModel
{
    [ObservableProperty]
    private IReadOnlyList<SyncDeviceRow> devices = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    private string? problem;

    public bool HasProblem => Problem is not null;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool isBusy;

    public bool IsIdle => !IsBusy;

    public override async Task AppearingAsync()
    {
        sync.DevicesChanged -= OnDevicesChanged;
        sync.DevicesChanged += OnDevicesChanged;
        sync.Received -= OnReceived;
        sync.Received += OnReceived;
        sync.PairingRequested = ConfirmNumberAsync;
        sync.ReplaceRequested = ConfirmReplaceAsync;
        Refresh();
        try
        {
            await sync.StartAsync();
        }
        catch (Exception exception)
        {
            // A locked keychain, for example: the reason only comes from the system.
            await TellAsync("Sync_FailedTitle", exception.Message);
        }

        Refresh();
    }

    public override async void Disappearing()
    {
        sync.DevicesChanged -= OnDevicesChanged;
        sync.Received -= OnReceived;
        sync.PairingRequested = null;
        sync.ReplaceRequested = null;
        try
        {
            await sync.StopAsync();
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"Syncing did not stop: {exception}");
        }
    }

    [RelayCommand]
    private Task PairAsync(SyncDeviceRow row) => RunAsync(() => sync.PairAsync(row.Device));

    [RelayCommand]
    private Task ForgetAsync(SyncDeviceRow row) => RunAsync(() => sync.ForgetAsync(row.Device));

    [RelayCommand]
    private async Task SyncAsync(SyncDeviceRow row)
    {
        var (merge, there, here) = (localization["Sync_Merge"], localization["Sync_ReplaceThere"], localization["Sync_ReplaceHere"]);
        var choice = await dialogs.ShowActionSheetAsync(localization.Format("Sync_ModeTitle", row.Name), localization["Common_Cancel"], [merge, there, here]);
        SyncMode mode;
        if (choice == merge)
        {
            mode = SyncMode.Merge;
        }
        else if (choice == there || choice == here)
        {
            mode = choice == there ? SyncMode.ReplaceThere : SyncMode.ReplaceHere;
            if (!await AskReplaceAsync(mode == SyncMode.ReplaceThere ? "Sync_ReplaceThereText" : "Sync_ReplaceHereText", row.Name))
            {
                return;
            }
        }
        else
        {
            return;
        }

        await RunAsync(async () =>
        {
            var result = await sync.SyncAsync(row.Device, mode);
            await TellAsync("Sync_DoneTitle", mode == SyncMode.ReplaceThere ? localization.Format("Sync_DoneThere", row.Name) : TextOf(result));
        });
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await action();
        }
        catch (NearbyException exception)
        {
            await TellAsync("Sync_FailedTitle", TextOf(exception.Error));
        }
        catch (SyncException exception)
        {
            await TellAsync("Sync_FailedTitle", localization[exception.Answer switch
            {
                SyncAnswer.Refused => "Sync_Refused",
                SyncAnswer.TooNew => "Sync_TooNew",
                SyncAnswer.ClocksDiffer => "Sync_ClocksDiffer",
                _ => "Sync_Unreadable",
            }]);
        }
        catch (Exception exception)
        {
            await TellAsync("Sync_FailedTitle", exception.Message);
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    private void Refresh()
    {
        Devices = [.. sync.Devices.Select(device => new SyncDeviceRow(device, localization[device.IsPaired ? "Sync_Paired" : "Sync_NotPaired"]))];
        Problem = sync.Problem is { } error ? TextOf(error) : null;
        IsSearching = Problem is null && Devices.Count == 0;
    }

    private void OnDevicesChanged(object? sender, EventArgs e) => Refresh();

    private async void OnReceived(object? sender, SyncReceived received) =>
        await dialogs.AlertAsync(localization.Format("Sync_ReceivedTitle", received.DeviceName), TextOf(received.Result), localization["Common_Close"]);

    private Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation) =>
        dialogs.ConfirmAsync(
            localization.Format("Sync_PairTitle", request.DeviceName),
            localization.Format("Sync_PairText", request.Code),
            localization["Sync_PairYes"],
            localization["Sync_PairNo"]).WaitAsync(cancellation);

    private async Task<bool> ConfirmReplaceAsync(string deviceName, CancellationToken cancellation)
    {
        var confirmed = await AskReplaceAsync("Sync_ReplaceAskedText", deviceName);
        if (confirmed && cancellation.IsCancellationRequested)
        {
            await TellAsync("Sync_FailedTitle", localization["Sync_OutOfTime"]);
        }

        return confirmed;
    }

    private Task<bool> AskReplaceAsync(string text, string deviceName) =>
        dialogs.ConfirmAsync(localization["Sync_ReplaceTitle"], localization.Format(text, deviceName), localization["Backup_Replace"], localization["Common_Cancel"]);

    private Task TellAsync(string title, string text) => dialogs.AlertAsync(localization[title], text, localization["Common_Close"]);

    private string TextOf(SyncResult result) =>
        result.IsEmpty ? localization["Sync_DoneNothing"] : localization.Format("Sync_DoneText", result.Added, result.Changed, result.Removed);

    private string TextOf(NearbyError error) => localization[error switch
    {
        NearbyError.NotPaired or NearbyError.WrongDevice => "Sync_MustPair",
        NearbyError.Refused => "Sync_Refused",
        NearbyError.Incompatible => "Sync_TooNew",
        NearbyError.PermissionDenied => "Sync_PermissionDenied",
        NearbyError.DiscoveryUnavailable => "Sync_Unavailable",
        NearbyError.ConnectionLost => "Sync_ConnectionLost",
        _ => "Sync_NotReachable",
    }];
}
