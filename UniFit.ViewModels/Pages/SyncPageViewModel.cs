using System.Diagnostics;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Nearby;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Data.Sharing;
using UniFit.Data.Sync;
using UniFit.Services.Localization;
using UniFit.Services.Sharing;
using UniFit.Services.Sync;
using UniFit.ViewModels.Sharing;

namespace UniFit.ViewModels.Pages;

public sealed record SyncDeviceRow(NearbyDevice Device, string State, bool IsSharing)
{
    public string Name => Device.Name;
    public bool IsPaired => Device.IsPaired;
    public bool IsNew => !Device.IsPaired;
    public bool CanSync => IsPaired && !IsSharing;
    public bool CanSend => IsPaired && IsSharing;
}

public sealed partial class SyncPartRow(SyncParts part, string name, bool isSelected, Action changed) : ObservableObject
{
    public SyncParts Part { get; } = part;
    public string Name { get; } = name;

    [ObservableProperty]
    private bool isSelected = isSelected;

    partial void OnIsSelectedChanged(bool value) => changed();
}

/// <summary>This device is visible to others only while the page is open.</summary>
public partial class SyncPageViewModel(
    ISyncService sync,
    ISharingService sharing,
    ShareFlow share,
    IDialogService dialogs,
    ILocalizationService localization) : PageViewModel, ISyncQuestions
{
    // Reminders would ring on both devices, and people often want different settings on a phone and a computer.
    private const SyncParts Usual = SyncParts.All & ~(SyncParts.Reminders | SyncParts.Settings);

    private static readonly SyncParts[] Choices =
        [SyncParts.Workouts, SyncParts.Goals, SyncParts.Plans, SyncParts.Profile, SyncParts.Equipment, SyncParts.Reminders, SyncParts.Settings];

    private SyncDeviceRow? target;
    private bool isSelecting;

    /// <summary>What is waiting to be sent, or null when the page is for syncing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSharing))]
    private string? outgoing;

    public bool IsSharing => Outgoing is not null;

    /// <summary>The user is choosing what to sync and how.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsDevices))]
    private bool isChoosing;

    public bool ShowsDevices => !IsChoosing;

    [ObservableProperty]
    private string choiceTitle = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<SyncPartRow> parts = [];

    [ObservableProperty]
    private bool isEverything;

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
        sync.ShareReceived -= OnShareReceived;
        sync.ShareReceived += OnShareReceived;
        sync.Questions = this;
        Outgoing = sharing.Outgoing is { } content ? sharing.Describe(content) : null;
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
        sync.ShareReceived -= OnShareReceived;
        IsChoosing = false;
        if (sync.Questions != this)
        {
            // Opened a second time, from the menu. That page has taken over already.
            return;
        }

        sync.Questions = null;
        sharing.Outgoing = null;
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
    private Task SendAsync(SyncDeviceRow row) => RunAsync(async () =>
    {
        if (sharing.Outgoing is { } content)
        {
            await sync.ShareAsync(row.Device, content);
            await TellAsync("Share_SentTitle", localization.Format("Share_SentText", row.Name, sharing.Describe(content)));
        }
    });

    [RelayCommand]
    private void Choose(SyncDeviceRow row)
    {
        var selected = Parts.Count == 0 ? Usual : Selected();
        target = row;
        ChoiceTitle = localization.Format("Sync_ChoiceTitle", row.Name);
        Parts = [.. Choices.Select(part => new SyncPartRow(part, NameOf(part), selected.HasFlag(part), OnPartChanged))];
        OnPartChanged();
        IsChoosing = true;
    }

    [RelayCommand]
    private void CancelChoice() => IsChoosing = false;

    [RelayCommand]
    private Task MergeAsync() => SyncAsync(SyncMode.Merge);

    [RelayCommand]
    private Task ReplaceThereAsync() => SyncAsync(SyncMode.ReplaceThere);

    [RelayCommand]
    private Task ReplaceHereAsync() => SyncAsync(SyncMode.ReplaceHere);

    partial void OnIsEverythingChanged(bool value)
    {
        if (isSelecting)
        {
            return;
        }

        isSelecting = true;
        foreach (var part in Parts)
        {
            part.IsSelected = value;
        }

        isSelecting = false;
    }

    private void OnPartChanged()
    {
        if (!isSelecting)
        {
            isSelecting = true;
            IsEverything = Parts.All(part => part.IsSelected);
            isSelecting = false;
        }
    }

    private SyncParts Selected() => Parts.Where(part => part.IsSelected).Aggregate(SyncParts.None, (all, row) => all | row.Part);

    private async Task SyncAsync(SyncMode mode)
    {
        if (target is not { } row)
        {
            return;
        }

        var selected = Selected();
        if (selected == SyncParts.None)
        {
            await TellAsync("Sync_ChoiceEmptyTitle", localization["Sync_ChoiceEmpty"]);
            return;
        }

        if (mode != SyncMode.Merge && !await AskReplaceAsync(mode == SyncMode.ReplaceThere ? "Sync_ReplaceThereText" : "Sync_ReplaceHereText", row.Name, selected))
        {
            return;
        }

        IsChoosing = false;
        await RunAsync(async () =>
        {
            var result = await sync.SyncAsync(row.Device, mode, selected);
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
        Devices = [.. sync.Devices.Select(device => new SyncDeviceRow(device, localization[device.IsPaired ? "Sync_Paired" : "Sync_NotPaired"], IsSharing))];
        Problem = sync.Problem is { } error ? TextOf(error) : null;
        IsSearching = Problem is null && Devices.Count == 0;
    }

    private void OnDevicesChanged(object? sender, EventArgs e) => Refresh();

    private async void OnReceived(object? sender, SyncReceived received) =>
        await dialogs.AlertAsync(localization.Format("Sync_ReceivedTitle", received.DeviceName), TextOf(received.Result), localization["Common_Close"]);

    private async void OnShareReceived(object? sender, ImportResult result) => await share.TellAsync(result);

    public Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation) =>
        dialogs.ConfirmAsync(
            localization.Format("Sync_PairTitle", request.DeviceName),
            localization.Format("Sync_PairText", request.Code),
            localization["Sync_PairYes"],
            localization["Sync_PairNo"]).WaitAsync(cancellation);

    public Task<bool> ConfirmSyncAsync(string deviceName, SyncMode mode, SyncParts parts, CancellationToken cancellation) => InTimeAsync(
        mode switch
        {
            SyncMode.ReplaceThere => AskReplaceAsync("Sync_ReplaceAskedText", deviceName, parts),
            SyncMode.ReplaceHere => AskAsync("Sync_GiveAskedText", deviceName, parts),
            _ => AskAsync("Sync_MergeAskedText", deviceName, parts),
        },
        cancellation);

    public Task<bool> ConfirmShareAsync(string deviceName, SharedContent content, CancellationToken cancellation) =>
        InTimeAsync(share.ConfirmAsync(deviceName, content), cancellation);

    private async Task<bool> InTimeAsync(Task<bool> question, CancellationToken cancellation)
    {
        var confirmed = await question;
        if (confirmed && cancellation.IsCancellationRequested)
        {
            await TellAsync("Sync_FailedTitle", localization["Sync_OutOfTime"]);
        }

        return confirmed;
    }

    private Task<bool> AskAsync(string text, string deviceName, SyncParts selected) =>
        dialogs.ConfirmAsync(localization["Sync_AskedTitle"], localization.Format(text, deviceName, NamesOf(selected)), localization["Sync_Allow"], localization["Sync_PairNo"]);

    private Task<bool> AskReplaceAsync(string text, string deviceName, SyncParts selected) =>
        dialogs.ConfirmAsync(localization["Sync_ReplaceTitle"], localization.Format(text, deviceName, NamesOf(selected)), localization["Backup_Replace"], localization["Common_Cancel"]);

    private string NameOf(SyncParts part) => localization[$"SyncPart_{part}"];

    private string NamesOf(SyncParts selected) => string.Join(", ", Choices.Where(part => selected.HasFlag(part)).Select(NameOf));

    private Task TellAsync(string title, string text) => dialogs.AlertAsync(localization[title], text, localization["Common_Close"]);

    private string TextOf(SyncResult result)
    {
        if (result.IsEmpty)
        {
            return localization["Sync_DoneNothing"];
        }

        var text = localization.Format("Sync_DoneText", result.Added, result.Changed, result.Removed);
        return result.HasNewSettings ? $"{text} {localization["Sync_DoneSettings"]}" : text;
    }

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
