using System.Net;
using AgredoApplication.Nearby;
using AgredoApplication.Nearby.Discovery;
using UniFit.Data.Content;
using UniFit.Data.Repository;
using UniFit.Data.Sync;
using UniFit.Models;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Backup;
using UniFit.Services.Reminders;
using UniFit.Services.Sync;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

/// <summary>Two devices with real databases and real encrypted connections. Only the search is replaced.</summary>
public sealed class SyncTests : IAsyncDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("unifit-sync").FullName;
    private readonly FakeNetwork network = new();
    private readonly List<Device> all = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var device in all)
        {
            await device.Nearby.DisposeAsync();
            device.Data.Dispose();
        }

        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task Merging_gives_both_everything()
    {
        var (phone, tablet) = await PairAsync();
        await phone.Data.SaveAsync(Workout(1));
        await tablet.Data.SaveAsync(Workout(2));
        await tablet.Data.SaveAsync(new UserPlan { Plan = new TrainingPlan { Id = "user-1", DaysPerWeek = 2, Name = { ["any"] = "Übung" }, Workouts = [new PlanWorkout { Items = [new PlanItem { ExerciseId = "situp", Amount = 9 }] }] } });
        await phone.Data.SaveAsync(new Reminder { Hour = 7 });
        SyncReceived? received = null;
        tablet.Sync.Received += (_, result) => received = result;

        Assert.Equal(new SyncResult(2, 0, 0), await SyncAsync(phone, SyncMode.Merge));

        Assert.Equal(("phone", new SyncResult(1, 0, 0)), (received!.DeviceName, received.Result));
        await HasDaysAsync(phone, 1, 2);
        await HasDaysAsync(tablet, 1, 2);
        Assert.Equal("Übung", Assert.Single(await phone.Data.GetAllAsync<UserPlan>()).Plan.Name["any"]);
        Assert.Single(await phone.Data.GetAllAsync<Reminder>());
        Assert.Empty(await tablet.Data.GetAllAsync<Reminder>());
        Assert.True((await SyncAsync(phone, SyncMode.Merge)).IsEmpty);
        Assert.True((await SyncAsync(tablet, SyncMode.Merge)).IsEmpty);
    }

    [Fact]
    public async Task Deleted_stays_deleted_and_the_newer_change_wins()
    {
        var (phone, tablet) = await PairAsync();
        var goal = new Goal { ExerciseId = "situp", TrainingExerciseId = "situp", Target = 50 };
        var workout = Workout(1);
        await phone.Data.SaveAsync(goal);
        await phone.Data.SaveAsync(workout);
        await SyncAsync(phone, SyncMode.Merge);

        phone.Time.Now += TimeSpan.FromMinutes(1);
        tablet.Time.Now += TimeSpan.FromMinutes(2);
        await phone.Data.DeleteAsync<WorkoutRecord>(workout.Id);
        goal.Target = 60;
        await phone.Data.SaveAsync(goal);
        goal.Target = 70;
        await tablet.Data.SaveAsync(goal);

        Assert.Equal(new SyncResult(0, 1, 0), await SyncAsync(phone, SyncMode.Merge));
        foreach (var device in all)
        {
            Assert.Empty(await device.Data.GetAllAsync<WorkoutRecord>());
            Assert.Equal(70, Assert.Single(await device.Data.GetAllAsync<Goal>()).Target);
        }
    }

    [Fact]
    public async Task Replacing_here_takes_the_other_state_but_keeps_the_reminders()
    {
        var (phone, tablet) = await PairAsync();
        await phone.Data.SaveAsync(Workout(1));
        await phone.Data.SaveAsync(new Reminder { Hour = 7 });
        await tablet.Data.SaveAsync(Workout(2));

        Assert.Equal(new SyncResult(1, 0, 1), await SyncAsync(phone, SyncMode.ReplaceHere));

        await HasDaysAsync(phone, 2);
        await HasDaysAsync(tablet, 2);
        Assert.Single(await phone.Data.GetAllAsync<Reminder>());
    }

    [Fact]
    public async Task Replacing_there_needs_a_yes_there()
    {
        var (phone, tablet) = await PairAsync();
        await phone.Data.SaveAsync(Workout(1));
        await tablet.Data.SaveAsync(Workout(2));

        Assert.Equal(SyncAnswer.Refused, (await Assert.ThrowsAsync<SyncException>(() => SyncAsync(phone, SyncMode.ReplaceThere))).Answer);
        tablet.Sync.ReplaceRequested = (_, _) => Task.FromResult(false);
        Assert.Equal(SyncAnswer.Refused, (await Assert.ThrowsAsync<SyncException>(() => SyncAsync(phone, SyncMode.ReplaceThere))).Answer);
        await HasDaysAsync(tablet, 2);

        tablet.Sync.ReplaceRequested = (name, _) => Task.FromResult(name == "phone");
        await SyncAsync(phone, SyncMode.ReplaceThere);
        await HasDaysAsync(tablet, 1);
        await HasDaysAsync(phone, 1);
    }

    [Fact]
    public async Task A_yes_that_comes_too_late_changes_nothing()
    {
        var (phone, tablet) = await PairAsync();
        await tablet.Data.SaveAsync(Workout(2));
        var asked = new TaskCompletionSource();
        var gone = new TaskCompletionSource();
        var answer = new TaskCompletionSource<bool>();
        tablet.Sync.ReplaceRequested = (_, token) =>
        {
            token.Register(gone.SetResult);
            asked.SetResult();
            return answer.Task;
        };

        using var cancel = new CancellationTokenSource();
        var sync = phone.Sync.SyncAsync(Assert.Single(phone.Sync.Devices), SyncMode.ReplaceThere, cancel.Token);
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sync);
        await gone.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        answer.SetResult(true);

        await Task.Delay(200, TestContext.Current.CancellationToken);
        await HasDaysAsync(tablet, 2);
    }

    [Fact]
    public async Task Different_clocks_are_noticed()
    {
        var (phone, tablet) = await PairAsync();
        await tablet.Data.SaveAsync(Workout(2));
        tablet.Time.Now += TimeSpan.FromHours(1);
        Assert.Equal(SyncAnswer.ClocksDiffer, (await Assert.ThrowsAsync<SyncException>(() => SyncAsync(phone, SyncMode.Merge))).Answer);
        await HasDaysAsync(phone);
    }

    [Fact]
    public async Task A_restored_backup_does_not_delete_what_is_newer_elsewhere()
    {
        var (phone, tablet) = await PairAsync();
        await phone.Data.SaveAsync(Workout(1));
        await SyncAsync(phone, SyncMode.Merge);
        await tablet.Data.SaveAsync(Workout(2));
        await phone.Data.ReplaceAllAsync([]);

        await SyncAsync(phone, SyncMode.Merge);
        await HasDaysAsync(phone, 1, 2);
        await HasDaysAsync(tablet, 1, 2);
    }

    [Fact]
    public async Task The_repository_reads_every_kind_of_data()
    {
        var device = Add("phone");
        var kinds = typeof(IEntity).Assembly.GetTypes().Where(type => type is { IsClass: true } && type.IsAssignableTo(typeof(IEntity))).ToList();
        await device.Data.ReplaceAllAsync([.. kinds.Select(type => (IEntity)Activator.CreateInstance(type)!)]);
        var snapshot = await device.Data.ReadAllAsync();
        Assert.Equal(kinds.Select(type => type.Name).Order(), snapshot.Entities.Select(entity => entity.GetType().Name).Order());
    }

    [Fact]
    public async Task Changes_get_newer_even_when_the_clock_was_set_back()
    {
        var device = Add("phone");
        var workout = Workout(1);
        await device.Data.SaveAsync(workout);
        var first = Assert.Single((await device.Data.ReadAllAsync()).Changes).ChangedAt;
        device.Time.Now -= TimeSpan.FromDays(1);
        await device.Data.DeleteAsync<WorkoutRecord>(workout.Id);
        var change = Assert.Single((await device.Data.ReadAllAsync()).Changes);
        Assert.Equal((first + 1, true, nameof(WorkoutRecord)), (change.ChangedAt, change.IsDeleted, change.Kind));
    }

    [Fact]
    public void The_same_entered_twice_becomes_one()
    {
        var left = Snapshot((new WeightEntry { Day = 5, Kilograms = 80 }, 10), (new EquipmentItem { Type = EquipmentType.Kettlebell, Kilograms = 16, Count = 1 }, 10), (new ActivePlan { PlanId = "a", CompletedWorkouts = 9 }, 10));
        var right = Snapshot((new WeightEntry { Day = 5, Kilograms = 81 }, 20), (new EquipmentItem { Type = EquipmentType.Kettlebell, Kilograms = 16, Count = 2 }, 5), (new ActivePlan { PlanId = "b" }, 30));

        var merged = BothWays(left, right);

        Assert.Equal(81, Assert.Single(merged.OfType<WeightEntry>()).Kilograms);
        Assert.Equal(1, Assert.Single(merged.OfType<EquipmentItem>()).Count);
        Assert.Equal("a", Assert.Single(merged.OfType<ActivePlan>()).PlanId);
    }

    [Fact]
    public void A_new_device_does_not_empty_the_profile()
    {
        var merged = BothWays(Snapshot((new UserProfile { BirthYear = 1990, HeightCm = 180 }, 10)), Snapshot((new UserProfile { HeightCm = 181 }, 20)));
        var profile = Assert.Single(merged.OfType<UserProfile>());
        Assert.Equal((1990, 181d), (profile.BirthYear!.Value, profile.HeightCm!.Value));
    }

    [Fact]
    public void Without_times_both_sides_still_agree()
    {
        var id = Guid.NewGuid();
        BothWays(new([new Goal { Id = id, Target = 1 }], []), new([new Goal { Id = id, Target = 2 }], []));

        // In doubt nothing is deleted.
        Assert.Single(BothWays(Snapshot((new Goal { Id = id }, 7)), new([], [new EntityChange { Id = id, Kind = nameof(Goal), ChangedAt = 7, IsDeleted = true }])));
    }

    /// <summary>The result must not depend on who starts, and doing it again must change nothing.</summary>
    private static IReadOnlyList<IEntity> BothWays(RepositorySnapshot left, RepositorySnapshot right)
    {
        var merged = SyncMerger.Merge(left, right);
        var expected = TextOf(merged);
        Assert.Equal(expected, TextOf(SyncMerger.Merge(right, left)));
        Assert.Equal(expected, TextOf(SyncMerger.Merge(left, merged)));
        Assert.Equal(expected, TextOf(SyncMerger.Merge(merged, right)));
        return merged.Entities;
    }

    private static string TextOf(RepositorySnapshot snapshot) => System.Text.Json.JsonSerializer.Serialize(new
    {
        Entities = snapshot.Entities.OrderBy(entity => entity.Id).Select(entity => System.Text.Json.JsonSerializer.Serialize(entity, entity.GetType())),
        Changes = snapshot.Changes.OrderBy(change => change.Id),
    });

    private static RepositorySnapshot Snapshot(params (IEntity Entity, long ChangedAt)[] entries) => new(
        [.. entries.Select(entry => entry.Entity)],
        [.. entries.Select(entry => new EntityChange { Id = entry.Entity.Id, Kind = entry.Entity.GetType().Name, ChangedAt = entry.ChangedAt })]);

    private static WorkoutRecord Workout(int day) => new() { Day = day, Sets = [new SetRecord { ExerciseId = "squat", Unit = MeasureUnit.Reps, Done = 12, Kilograms = 7.5 }] };

    private static async Task HasDaysAsync(Device device, params int[] days) =>
        Assert.Equal(days, (await device.Data.GetAllAsync<WorkoutRecord>()).Select(workout => workout.Day).Order());

    private static Task<SyncResult> SyncAsync(Device from, SyncMode mode) =>
        from.Sync.SyncAsync(Assert.Single(from.Sync.Devices), mode, TestContext.Current.CancellationToken);

    private async Task<(Device Phone, Device Tablet)> PairAsync()
    {
        var (phone, tablet) = (Add("phone"), Add("tablet"));
        var codes = new List<string>();
        foreach (var device in all)
        {
            device.Sync.PairingRequested = (request, _) =>
            {
                lock (codes)
                {
                    codes.Add(request.Code);
                }

                return Task.FromResult(true);
            };
            await device.Sync.StartAsync();
        }

        await phone.Sync.PairAsync(Assert.Single(phone.Sync.Devices));
        Assert.Equal(2, codes.Count);
        Assert.Equal(codes[0], codes[1]);
        return (phone, tablet);
    }

    private Device Add(string name)
    {
        var time = new FakeTime();
        var data = new LiteDbRepository(Path.Combine(folder, $"{name}.db"), time);
        var nearby = new NearbyService(new NearbyOptions { ServiceType = "_unifit._tcp", DeviceName = name }, new FileNearbyStore(Path.Combine(folder, $"{name}.key")), new FakeDiscovery(network));
        var sync = new SyncService(nearby, data, new BackupCheck(new ContentCatalog()), new WorkoutRunner(new FakeTicker(), time, new SilentCues()), new NoReminders(), time);
        var device = new Device(data, nearby, sync, time);
        all.Add(device);
        return device;
    }

    private sealed record Device(LiteDbRepository Data, NearbyService Nearby, SyncService Sync, FakeTime Time);

    private sealed class FakeNetwork
    {
        public List<(FakeDiscovery Owner, DiscoveredService Service)> Services { get; } = [];
    }

    private sealed class FakeDiscovery(FakeNetwork network) : IServiceDiscovery
    {
        public event Action<DiscoveredService>? Found;
        public event Action<string>? Lost;
        public event Action<NearbyException>? Failed { add { } remove { } }

        public Task StartAsync(ServiceAnnouncement announcement, CancellationToken cancellation)
        {
            var service = new DiscoveredService(announcement.Name, [new IPEndPoint(IPAddress.Loopback, announcement.Port)], announcement.Text);
            foreach (var (owner, other) in network.Services)
            {
                owner.Found?.Invoke(service);
                Found?.Invoke(other);
            }

            network.Services.Add((this, service));
            return Task.CompletedTask;
        }

        public Task StopAsync()
        {
            foreach (var entry in network.Services.Where(entry => entry.Owner == this).ToList())
            {
                network.Services.Remove(entry);
                network.Services.ForEach(other => other.Owner.Lost?.Invoke(entry.Service.Name));
            }

            return Task.CompletedTask;
        }
    }

    private sealed class NoReminders : IReminderService
    {
        public Task<IReadOnlyList<Reminder>> GetAllAsync() => throw new NotSupportedException();
        public Task<Reminder?> AddAsync() => throw new NotSupportedException();
        public Task<bool> SaveAsync(Reminder reminder) => throw new NotSupportedException();
        public Task DeleteAsync(Guid id) => throw new NotSupportedException();
        public Task RefreshAsync() => Task.CompletedTask;
    }
}
