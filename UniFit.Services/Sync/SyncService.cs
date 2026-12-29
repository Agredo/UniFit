using System.Diagnostics;
using System.Text.Json;
using AgredoApplication.Nearby;
using UniFit.Data.Backup;
using UniFit.Data.Repository;
using UniFit.Data.Sync;
using UniFit.Models;
using UniFit.Services.Backup;
using UniFit.Services.Reminders;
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
    private readonly TimeProvider time;
    private readonly SemaphoreSlim gate = new(1, 1);
    private SynchronizationContext? ui;
    private bool isWanted;

    public SyncService(INearby nearby, IRepository repository, BackupCheck check, IWorkoutRunner runner, IReminderService reminders, TimeProvider time)
    {
        this.nearby = nearby;
        this.repository = repository;
        this.check = check;
        this.runner = runner;
        this.reminders = reminders;
        this.time = time;
        nearby.DevicesChanged += (_, _) => DevicesChanged?.Invoke(this, EventArgs.Empty);
        nearby.Connected = AnswerAsync;
    }

    public event EventHandler? DevicesChanged;

    public event EventHandler<SyncReceived>? Received;

    public IReadOnlyList<NearbyDevice> Devices => nearby.Devices;

    public NearbyError? Problem => nearby.DiscoveryError?.Error;

    public ConfirmPairing? PairingRequested
    {
        get => nearby.PairingRequested;
        set => nearby.PairingRequested = value;
    }

    public Func<string, CancellationToken, Task<bool>>? ReplaceRequested { get; set; }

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
        nearby.PairAsync(device, PairingRequested ?? throw new InvalidOperationException("Nobody can confirm the number."));

    public Task ForgetAsync(NearbyDevice device) => nearby.ForgetAsync(device);

    public async Task<SyncResult> SyncAsync(NearbyDevice device, SyncMode mode, CancellationToken cancellation = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(mode == SyncMode.ReplaceThere ? PatienceForPeople : Patience);
        try
        {
            await using var connection = await nearby.ConnectAsync(device, limit.Token);
            var request = mode == SyncMode.ReplaceHere ? NewMessage() : await PackAsync();
            request.Mode = mode;
            await connection.SendAsync(RequestTopic, request.ToJson(), limit.Token);
            var answer = await ReadAsync(await connection.ReceiveAsync(limit.Token), AnswerTopic, limit.Token);
            if (answer.Answer != SyncAnswer.Done)
            {
                throw new SyncException(answer.Answer ?? SyncAnswer.Unreadable);
            }

            return mode == SyncMode.ReplaceThere ? new SyncResult(0, 0, 0) : await ApplyAsync(Unpack(answer), mode == SyncMode.Merge);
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
        SyncResult? result = null;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            limit.CancelAfter(Patience);
            var request = await ReadAsync(await connection.ReceiveAsync(limit.Token), RequestTopic, limit.Token);
            switch (request.Mode)
            {
                case SyncMode.Merge:
                    result = await ApplyAsync(Unpack(request), isMerge: true);
                    answer = await PackAsync();
                    break;
                case SyncMode.ReplaceThere:
                    var data = Unpack(request);
                    if (!await AskAsync(connection, cancellation))
                    {
                        throw new SyncException(SyncAnswer.Refused);
                    }

                    result = await ApplyAsync(data, isMerge: false);
                    answer = NewMessage();
                    break;
                case SyncMode.ReplaceHere:
                    answer = await PackAsync();
                    break;
                default:
                    throw new SyncException(SyncAnswer.TooNew);
            }

            answer.Answer = SyncAnswer.Done;
        }
        catch (SyncException exception)
        {
            answer = NewMessage();
            answer.Answer = exception.Answer;
        }

        if (result is not null)
        {
            // The data is here already, whatever happens to the answer.
            Post(() => Received?.Invoke(this, new SyncReceived(connection.Device.Name, result)));
        }

        await connection.SendAsync(AnswerTopic, answer.ToJson(), cancellation);
    }

    private SyncMessage NewMessage() => new() { Now = time.GetUtcNow().ToUnixTimeMilliseconds() };

    private async Task<SyncMessage> PackAsync()
    {
        var snapshot = SyncMerger.Shared(await repository.ReadAllAsync());
        var message = NewMessage();
        message.Data = BackupContent.From(snapshot.Entities);
        message.Changes = [.. snapshot.Changes];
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

        return (time.GetUtcNow() - DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(content.Now, 0, DateTimeOffset.MaxValue.ToUnixTimeMilliseconds()))).Duration() > ClockTolerance
            ? throw new SyncException(SyncAnswer.ClocksDiffer)
            : content;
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

    private async Task<SyncResult> ApplyAsync(RepositorySnapshot there, bool isMerge)
    {
        SyncResult? result = null;
        await gate.WaitAsync();
        try
        {
            await repository.ChangeAllAsync(here =>
            {
                var next = isMerge ? SyncMerger.Merge(here, there) : SyncMerger.Replace(here, there);
                result = Difference(here, next);
                return next;
            });
        }
        finally
        {
            gate.Release();
        }

        if (!isMerge && runner.Workout is not null)
        {
            // It belongs to goals and plans that may be gone now.
            Post(runner.Cancel);
        }

        await reminders.RefreshAsync();
        return result!;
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

    private async Task<bool> AskAsync(NearbyConnection connection, CancellationToken cancellation)
    {
        if (ReplaceRequested is not { } ask)
        {
            return false;
        }

        using var gone = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(async () =>
        {
            try
            {
                answer.TrySetResult(await ask(connection.Device.Name, gone.Token));
            }
            catch (Exception exception)
            {
                Trace.TraceWarning($"Nobody could be asked: {exception}");
                answer.TrySetResult(false);
            }
        });

        // The other device says nothing more. If something comes, it is the end of the connection.
        var end = connection.ReceiveAsync(cancellation);
        if (await Task.WhenAny(answer.Task, end) == end)
        {
            await gone.CancelAsync();
            await end;
            throw Lost();
        }

        _ = end.ContinueWith(task => task.Exception, TaskScheduler.Default);
        return await answer.Task;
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
