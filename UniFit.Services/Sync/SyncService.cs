using System.Diagnostics;
using System.Text.Json;
using AgredoApplication.Nearby;
using UniFit.Data.Backup;
using UniFit.Data.Repository;
using UniFit.Data.Sharing;
using UniFit.Data.Sync;
using UniFit.Models;
using UniFit.Models.Reminders;
using UniFit.Services.Backup;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Sharing;
using UniFit.Services.Support;
using UniFit.Services.Training;

namespace UniFit.Services.Sync;

public sealed class SyncService : ISyncService
{
    private const string RequestTopic = "sync.request";
    private const string AnswerTopic = "sync.answer";
    private const int MaximumBytes = 64 * 1024 * 1024;

    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);

    // Somebody has to read the question on the other device first.
    private static readonly TimeSpan PatienceForPeople = TimeSpan.FromMinutes(3);

    private readonly INearby nearby;
    private readonly IRepository repository;
    private readonly BackupCheck check;
    private readonly IWorkoutRunner runner;
    private readonly IReminderService reminders;
    private readonly INotificationScheduler notifications;
    private readonly ISharingService sharing;
    private readonly IAppSettings settings;
    private readonly SettingsTransfer transfer;
    private readonly SupportMemory support;
    private readonly TimeProvider time;
    private readonly SemaphoreSlim gate = new(1, 1);
    private SynchronizationContext? ui;
    private bool isWanted;

    public SyncService(
        INearby nearby,
        IRepository repository,
        BackupCheck check,
        IWorkoutRunner runner,
        IReminderService reminders,
        INotificationScheduler notifications,
        ISharingService sharing,
        IAppSettings settings,
        SettingsTransfer transfer,
        SupportMemory support,
        TimeProvider time)
    {
        this.nearby = nearby;
        this.repository = repository;
        this.check = check;
        this.runner = runner;
        this.reminders = reminders;
        this.notifications = notifications;
        this.sharing = sharing;
        this.settings = settings;
        this.transfer = transfer;
        this.support = support;
        this.time = time;
        nearby.DevicesChanged += (_, _) => DevicesChanged?.Invoke(this, EventArgs.Empty);
        nearby.Connected = AnswerAsync;
    }

    public event EventHandler? DevicesChanged;

    public event EventHandler<SyncReceived>? Received;

    public event EventHandler<ImportResult>? ShareReceived;

    public IReadOnlyList<NearbyDevice> Devices => nearby.Devices;

    public NearbyError? Problem => nearby.DiscoveryError?.Error;

    public ISyncQuestions? Questions
    {
        get;
        set
        {
            field = value;
            nearby.PairingRequested = value is null ? null : value.ConfirmNumberAsync;
        }
    }

    public Task StartAsync()
    {
        ui = SynchronizationContext.Current;
        isWanted = true;
        return nearby.StartAsync();
    }

    public Task StopAsync()
    {
        isWanted = false;
        return nearby.StopAsync();
    }

    public Task PauseAsync() => isWanted ? nearby.StopAsync() : Task.CompletedTask;

    public Task ResumeAsync() => isWanted ? nearby.StartAsync() : Task.CompletedTask;

    public Task PairAsync(NearbyDevice device) =>
        nearby.PairAsync(device, (Questions ?? throw new InvalidOperationException("Nobody can confirm the number.")).ConfirmNumberAsync);

    public Task ForgetAsync(NearbyDevice device) => nearby.ForgetAsync(device);

    public async Task<SyncResult> SyncAsync(NearbyDevice device, SyncMode mode, SyncParts parts, CancellationToken cancellation = default)
    {
        var request = mode == SyncMode.ReplaceHere ? NewMessage() : await PackAsync(parts);
        (request.Mode, request.Parts) = (mode, parts);
        var answer = await AskOtherAsync(device, request, cancellation);
        if (mode == SyncMode.ReplaceThere)
        {
            return new SyncResult(0, 0, 0);
        }

        CheckClock(answer);
        return await ApplyAsync(answer, Unpack(answer), parts, isMerge: mode == SyncMode.Merge);
    }

    public async Task ShareAsync(NearbyDevice device, SharedContent content, CancellationToken cancellation = default)
    {
        var request = NewMessage();
        request.Shared = content;
        await AskOtherAsync(device, request, cancellation);
    }

    private async Task<SyncMessage> AskOtherAsync(NearbyDevice device, SyncMessage request, CancellationToken cancellation)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(PatienceForPeople);
        try
        {
            await using var connection = await nearby.ConnectAsync(device, limit.Token);
            await connection.SendAsync(RequestTopic, request.ToJson(), limit.Token);
            var answer = await ReadAsync(await connection.ReceiveAsync(limit.Token), AnswerTopic, limit.Token);
            return answer.Answer == SyncAnswer.Done ? answer : throw new SyncException(answer.Answer ?? SyncAnswer.Unreadable);
        }
        catch (OperationCanceledException exception) when (!cancellation.IsCancellationRequested)
        {
            throw new NearbyException(NearbyError.NotReachable, "The other device does not answer.", exception);
        }
        catch (IOException exception)
        {
            throw new NearbyException(NearbyError.ConnectionLost, "The connection broke off.", exception);
        }
    }

    private async Task AnswerAsync(NearbyConnection connection, CancellationToken cancellation)
    {
        SyncMessage answer;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(Patience);
            var request = await ReadAsync(await connection.ReceiveAsync(limit.Token), RequestTopic, limit.Token);
            answer = request.Shared is { } shared
                ? await TakeAsync(connection, shared, cancellation)
                : await SyncAsync(connection, request, cancellation);
            answer.Answer = SyncAnswer.Done;
        }
        catch (SyncException exception)
        {
            answer = NewMessage();
            answer.Answer = exception.Answer;
        }

        await connection.SendAsync(AnswerTopic, answer.ToJson(), cancellation);
    }

    private async Task<SyncMessage> TakeAsync(NearbyConnection connection, SharedContent shared, CancellationToken cancellation)
    {
        try
        {
            sharing.Check(shared);
        }
        catch (ShareException exception)
        {
            throw new SyncException(exception.Problem == ShareProblem.TooNew ? SyncAnswer.TooNew : SyncAnswer.Unreadable);
        }

        await AskHereAsync(connection, (questions, token) => questions.ConfirmShareAsync(connection.Device.Name, shared, token), cancellation);
        var result = await sharing.ImportAsync(shared);
        Post(() => ShareReceived?.Invoke(this, result));
        return NewMessage();
    }

    private async Task<SyncMessage> SyncAsync(NearbyConnection connection, SyncMessage request, CancellationToken cancellation)
    {
        if (request.Mode is not { } mode || !Enum.IsDefined(mode) || request.Parts == SyncParts.None || (request.Parts & ~SyncParts.All) != 0)
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }

        CheckClock(request);
        var data = mode == SyncMode.ReplaceHere ? null : Unpack(request);
        await AskHereAsync(connection, (questions, token) => questions.ConfirmSyncAsync(connection.Device.Name, mode, request.Parts, token), cancellation);
        if (data is not null)
        {
            var result = await ApplyAsync(request, data, request.Parts, isMerge: mode == SyncMode.Merge);

            // The data is here already, whatever happens to the answer.
            Post(() => Received?.Invoke(this, new SyncReceived(connection.Device.Name, result)));
        }

        return mode == SyncMode.ReplaceThere ? NewMessage() : await PackAsync(request.Parts);
    }

    private SyncMessage NewMessage() => new() { Now = time.GetUtcNow().ToUnixTimeMilliseconds() };

    private async Task<SyncMessage> PackAsync(SyncParts parts)
    {
        var snapshot = SyncMerger.Select(await repository.ReadAllAsync(), parts);
        var message = NewMessage();
        message.Data = BackupContent.From(snapshot.Entities);
        message.Changes = [.. snapshot.Changes];
        if (parts.HasFlag(SyncParts.Settings))
        {
            message.Data.Settings = transfer.Read();
            message.Data.Support = support.Read();
            message.SettingsChangedAt = settings.ChangedAt;
        }

        return message;
    }

    private async Task<SyncMessage> ReadAsync(NearbyMessage? message, string topic, CancellationToken cancellation)
    {
        if (message is null)
        {
            throw Lost();
        }

        if (message.Topic != topic || message.Length > MaximumBytes)
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }

        SyncMessage content;
        try
        {
            content = SyncMessage.Read(await message.ReadAllAsync(MaximumBytes, cancellation));
        }
        catch (JsonException)
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }

        if (content.Format != SyncMessage.CurrentFormat)
        {
            throw new SyncException(SyncAnswer.TooNew);
        }

        return content;
    }

    private void CheckClock(SyncMessage message)
    {
        var now = DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(message.Now, 0, DateTimeOffset.MaxValue.ToUnixTimeMilliseconds()));
        if ((time.GetUtcNow() - now).Duration() > ClockTolerance)
        {
            throw new SyncException(SyncAnswer.ClocksDiffer);
        }
    }

    private RepositorySnapshot Unpack(SyncMessage message)
    {
        if (message.Data is not { } data || message.Changes is not { } changes)
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }

        // One id twice would be one entry too many in every list that follows.
        if (HasTwins(data.Entities.Select(entity => entity.Id)) || HasTwins(changes.Select(change => change.Id)))
        {
            throw new SyncException(SyncAnswer.Unreadable);
        }

        try
        {
            check.Check(data);
        }
        catch (BackupException exception)
        {
            throw new SyncException(exception.Problem == BackupProblem.TooNew ? SyncAnswer.TooNew : SyncAnswer.Unreadable);
        }

        return new RepositorySnapshot(data.Entities, changes);

        static bool HasTwins(IEnumerable<Guid> ids) => ids.GroupBy(id => id).Any(group => group.Count() > 1);
    }

    private async Task<SyncResult> ApplyAsync(SyncMessage message, RepositorySnapshot there, SyncParts parts, bool isMerge)
    {
        SyncResult? result = null;
        await gate.WaitAsync();
        try
        {
            await repository.ChangeAllAsync(here =>
            {
                var next = isMerge ? SyncMerger.Merge(here, there, parts) : SyncMerger.Replace(here, there, parts);
                result = Difference(here, next);
                return next;
            });
        }
        finally
        {
            gate.Release();
        }

        if (!isMerge && (parts & (SyncParts.Goals | SyncParts.Plans)) != 0 && runner.Workout is not null)
        {
            // It belongs to goals and plans that may be gone now.
            Post(runner.Cancel);
        }

        if (parts.HasFlag(SyncParts.Reminders) && (await repository.GetAllAsync<Reminder>()).Any(reminder => reminder.IsEnabled))
        {
            // On this device nobody may have asked for it yet.
            await RunAsync(notifications.RequestPermissionAsync);
        }

        if (parts.HasFlag(SyncParts.Settings))
        {
            // Independent of what is newer: support does not get lost, not even when this device takes over the other's data.
            support.Take(message.Data!.Support);
            if (await RunAsync(() => Task.FromResult(TakeSettings(message, isMerge))))
            {
                result = result! with { HasNewSettings = true };
            }
        }

        await reminders.RefreshAsync();
        return result!;
    }

    private bool TakeSettings(SyncMessage message, bool isMerge)
    {
        var (here, there) = (transfer.Read(), message.Data!.Settings);
        if (here == there)
        {
            settings.ChangedAt = Math.Max(settings.ChangedAt, message.SettingsChangedAt);
            return false;
        }

        // Without a newer one both devices still have to choose the same.
        var newer = message.SettingsChangedAt.CompareTo(settings.ChangedAt);
        if (isMerge && (newer < 0 || (newer == 0 && string.CompareOrdinal(there.ToString(), here.ToString()) < 0)))
        {
            return false;
        }

        transfer.Apply(there);
        settings.ChangedAt = message.SettingsChangedAt;
        return true;
    }

    private static SyncResult Difference(RepositorySnapshot before, RepositorySnapshot after)
    {
        var (old, next) = (before.Entities.ToDictionary(entity => entity.Id, TextOf), after.Entities.ToDictionary(entity => entity.Id, TextOf));
        return new SyncResult(
            next.Keys.Count(id => !old.ContainsKey(id)),
            next.Count(entry => old.TryGetValue(entry.Key, out var text) && text != entry.Value),
            old.Keys.Count(id => !next.ContainsKey(id)));

        static string TextOf(IEntity entity) => Convert.ToBase64String(BackupContent.From([entity]).ToJson());
    }

    /// <exception cref="SyncException">The person said no, or there is nobody to ask.</exception>
    private async Task AskHereAsync(NearbyConnection connection, Func<ISyncQuestions, CancellationToken, Task<bool>> ask, CancellationToken cancellation)
    {
        if (Questions is not { } questions)
        {
            throw new SyncException(SyncAnswer.Refused);
        }

        using var gone = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var answer = RunAsync(() => ask(questions, gone.Token));

        // The other device says nothing more. If something comes, it is the end of the connection.
        var end = connection.ReceiveAsync(cancellation);
        if (await Task.WhenAny(answer, end) == end)
        {
            await gone.CancelAsync();
            await end;
            throw Lost();
        }

        _ = end.ContinueWith(task => task.Exception, TaskScheduler.Default);
        if (!await answer)
        {
            throw new SyncException(SyncAnswer.Refused);
        }
    }

    /// <summary>Runs something on the UI thread. If it fails, that counts as a no.</summary>
    private Task<bool> RunAsync(Func<Task<bool>> action)
    {
        var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(async () =>
        {
            try
            {
                result.TrySetResult(await action());
            }
            catch (Exception exception)
            {
                Trace.TraceWarning($"Syncing: {exception}");
                result.TrySetResult(false);
            }
        });
        return result.Task;
    }

    private static NearbyException Lost() => new(NearbyError.ConnectionLost, "The other device closed the connection.");

    private void Post(Action action)
    {
        if (ui is { } context)
        {
            context.Post(_ => action(), null);
        }
        else
        {
            action();
        }
    }
}
