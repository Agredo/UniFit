using System.Net;
using AgredoApplication.Nearby;
using AgredoApplication.Nearby.Discovery;
using UniFit.Data.Content;
using UniFit.Data.Repository;
using UniFit.Data.Sharing;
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
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Sharing;
using UniFit.Services.Sync;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

/// <summary>Two devices with real databases and real encrypted connections. Only the search is replaced.</summary>
public sealed class SyncTests : IAsyncDisposable
{
    private const SyncParts Usual = SyncParts.All & ~(SyncParts.Reminders | SyncParts.Settings);

    private readonly string folder = Directory.CreateTempSubdirectory("unifit-sync").FullName;
    private readonly FakeNetwork network = new();
    private readonly FakeFiles files = new();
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
    public async Task Nothing_happens_without_a_yes_there()
    {
        var (phone, tablet) = await PairAsync();
        await phone.Data.SaveAsync(Workout(1));
        await tablet.Data.SaveAsync(Workout(2));

        tablet.Person.Answer = (_, _, _) => Task.FromResult(false);
        foreach (var mode in Enum.GetValues<SyncMode>())
        {
            Assert.Equal(SyncAnswer.Refused, (await Assert.ThrowsAsync<SyncException>(() => SyncAsync(phone, mode))).Answer);
        }

        await HasDaysAsync(phone, 1);
        await HasDaysAsync(tablet, 2);

        tablet.Person.Answer = (name, what, _) => Task.FromResult(name == "phone" && what == $"{SyncMode.ReplaceThere} {Usual}");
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
        tablet.Person.Answer = (_, _, token) =>
        {
            token.Register(gone.SetResult);
            asked.SetResult();
            return answer.Task;
        };

        using var cancel = new CancellationTokenSource();
        var sync = phone.Sync.SyncAsync(Assert.Single(phone.Sync.Devices), SyncMode.ReplaceThere, Usual, cancel.Token);
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sync);
        await gone.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        answer.SetResult(true);

        await Task.Delay(200, TestContext.Current.CancellationToken);
        await HasDaysAsync(tablet, 2);
    }

    [Fact]
    public async Task Only_the_chosen_parts_are_touched()
    {
        var (phone, tablet) = await PairAsync();
        await phone.Data.SaveAsync(Workout(1));
        await phone.Data.SaveAsync(new WeightEntry { Day = 1, Kilograms = 80 });
        await phone.Data.SaveAsync(new Reminder { Hour = 7 });
        await tablet.Data.SaveAsync(Workout(2));
        await tablet.Data.SaveAsync(new WeightEntry { Day = 2, Kilograms = 81 });

        await SyncAsync(phone, SyncMode.Merge, SyncParts.Profile | SyncParts.Reminders);
        await HasDaysAsync(phone, 1);
        await HasDaysAsync(tablet, 2);
        Assert.Equal(2, (await phone.Data.GetAllAsync<WeightEntry>()).Count);
        Assert.Equal(7, Assert.Single(await tablet.Data.GetAllAsync<Reminder>()).Hour);

        await SyncAsync(phone, SyncMode.ReplaceThere, SyncParts.Workouts);
        await HasDaysAsync(tablet, 1);
        Assert.Equal(2, (await tablet.Data.GetAllAsync<WeightEntry>()).Count);
        Assert.Single(await tablet.Data.GetAllAsync<Reminder>());
    }

    [Fact]
    public async Task The_newer_settings_win()
    {
        var (phone, tablet) = await PairAsync();
        (phone.Settings.VoiceCues, phone.Settings.OnlineAccess, phone.Settings.ChangedAt) = (true, true, 10);
        (tablet.Settings.Language, tablet.Settings.ChangedAt) = ("de", 20);

        Assert.True((await SyncAsync(phone, SyncMode.Merge)).IsEmpty);
        Assert.Equal("en", phone.Settings.Language);

        Assert.True((await SyncAsync(phone, SyncMode.Merge, SyncParts.All)).HasNewSettings);
        Assert.Equal(("de", false, 20L), (phone.Settings.Language, phone.Settings.VoiceCues, phone.Settings.ChangedAt));
        Assert.True(phone.Settings.OnlineAccess);
        Assert.False(tablet.Settings.OnlineAccess);

        phone.Settings.ReadExercises = true;
        await SyncAsync(phone, SyncMode.ReplaceThere, SyncParts.Settings);
        Assert.True(tablet.Settings.ReadExercises);
    }

    [Fact]
    public async Task A_plan_is_sent_to_another_device_and_added_only_once()
    {
        var (phone, tablet) = await PairAsync();
        var id = await phone.Plans.SaveUserPlanAsync(NewPlan("Übung: A/B"));
        var content = (await phone.Sharing.FromPlanAsync(id))!;
        var device = Assert.Single(phone.Sync.Devices);
        ImportResult? received = null;
        tablet.Sync.ShareReceived += (_, result) => received = result;

        tablet.Person.Answer = (_, _, _) => Task.FromResult(false);
        await Assert.ThrowsAsync<SyncException>(() => phone.Sync.ShareAsync(device, content, TestContext.Current.CancellationToken));
        Assert.Empty(await tablet.Data.GetAllAsync<UserPlan>());

        tablet.Person.Answer = (_, what, _) => Task.FromResult(what == "share");
        await phone.Sync.ShareAsync(device, content, TestContext.Current.CancellationToken);
        Assert.Equal(new ImportResult(1, 0), received);
        await phone.Sync.ShareAsync(device, content, TestContext.Current.CancellationToken);
        Assert.True(received!.IsEmpty);
        Assert.Equal(id, Assert.Single(await tablet.Data.GetAllAsync<UserPlan>()).Plan.Id);

        // Changed on one side: nobody loses his version.
        var changed = (await phone.Plans.FindAsync(id))!;
        changed.DaysPerWeek = 5;
        await phone.Plans.SaveUserPlanAsync(changed);
        content = (await phone.Sharing.FromPlanAsync(id))!;
        await phone.Sync.ShareAsync(device, content, TestContext.Current.CancellationToken);
        await phone.Sync.ShareAsync(device, content, TestContext.Current.CancellationToken);
        Assert.Equal([2, 5], (await tablet.Data.GetAllAsync<UserPlan>()).Select(entry => entry.Plan.DaysPerWeek).Order());
    }

    [Fact]
    public async Task Files_carry_plans_and_equipment()
    {
        var (phone, tablet) = (Add("phone"), Add("tablet"));
        await phone.Sharing.ShareFileAsync((await phone.Sharing.FromPlanAsync(await phone.Plans.SaveUserPlanAsync(NewPlan("Übung: A/B"))))!);
        Assert.Equal("UniFit-Übung--A-B.json", files.Name);
        Assert.Equal(new ImportResult(1, 0), await tablet.Sharing.ImportAsync((await tablet.Sharing.OpenFileAsync())!));
        Assert.Equal("Übung: A/B", Assert.Single(await tablet.Data.GetAllAsync<UserPlan>()).Plan.Name["any"]);

        Assert.Null(await phone.Sharing.FromEquipmentAsync());
        await phone.Data.SaveAsync(new EquipmentItem { Type = EquipmentType.Kettlebell, Kilograms = 16, Count = 3 });
        await phone.Data.SaveAsync(new EquipmentItem { Type = EquipmentType.Bench });
        await tablet.Data.SaveAsync(new EquipmentItem { Type = EquipmentType.Kettlebell, Kilograms = 16, Count = 2 });
        await tablet.Data.SaveAsync(new EquipmentItem { Type = EquipmentType.Rack });
        await phone.Sharing.SaveFileAsync((await phone.Sharing.FromEquipmentAsync())!);
        Assert.Equal(new ImportResult(0, 2), await tablet.Sharing.ImportAsync((await tablet.Sharing.OpenFileAsync())!));
        Assert.True((await tablet.Sharing.ImportAsync((await tablet.Sharing.OpenFileAsync())!)).IsEmpty);
        var items = await tablet.Data.GetAllAsync<EquipmentItem>();
        Assert.Equal((3, 3), (items.Count, items.Single(item => item.Type == EquipmentType.Kettlebell).Count));
    }

    [Theory]
    [InlineData("", ShareProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 1 }""", ShareProblem.IsBackup)]
    [InlineData("""{ "app": "UniFit.Share", "format": 1 }""", ShareProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit.Share", "format": 2 }""", ShareProblem.TooNew)]
    [InlineData("""{ "app": "UniFit.Share", "format": 1, "plans": [{ "plan": { "daysPerWeek": 0 } }] }""", ShareProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit.Share", "format": 1, "equipment": [{ "type": "Bench", "count": -1 }] }""", ShareProblem.Unreadable)]
    public async Task Unusable_files_are_refused(string json, ShareProblem problem)
    {
        files.Content = System.Text.Encoding.UTF8.GetBytes(json);
        Assert.Equal(problem, (await Assert.ThrowsAsync<ShareException>(() => Add("phone").Sharing.OpenFileAsync())).Problem);
    }

    [Fact]
    public async Task A_shared_plan_cannot_be_restored_as_a_backup() =>
        Assert.NotEqual(UniFit.Data.Backup.BackupContent.AppName, (await UniFit.Data.Backup.BackupContent.ReadAsync(new MemoryStream(SharedContent.Create().ToJson()))).App);

    [Fact]
    public void Every_kind_of_data_belongs_to_a_part()
    {
        var kinds = typeof(IEntity).Assembly.GetTypes().Where(type => type is { IsClass: true } && type.IsAssignableTo(typeof(IEntity)));
        Assert.All(kinds, kind => Assert.NotEqual(SyncParts.None, SyncMerger.PartOf(kind.Name)));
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

    private static TrainingPlan NewPlan(string name) =>
        new() { DaysPerWeek = 2, Name = { ["any"] = name }, Workouts = [new PlanWorkout { Items = [new PlanItem { ExerciseId = "situp", Amount = 9 }] }] };

    private static WorkoutRecord Workout(int day) => new() { Day = day, Sets = [new SetRecord { ExerciseId = "squat", Unit = MeasureUnit.Reps, Done = 12, Kilograms = 7.5 }] };

    private static async Task HasDaysAsync(Device device, params int[] days) =>
        Assert.Equal(days, (await device.Data.GetAllAsync<WorkoutRecord>()).Select(workout => workout.Day).Order());

    private static Task<SyncResult> SyncAsync(Device from, SyncMode mode, SyncParts parts = Usual) =>
        from.Sync.SyncAsync(Assert.Single(from.Sync.Devices), mode, parts, TestContext.Current.CancellationToken);

    private async Task<(Device Phone, Device Tablet)> PairAsync()
    {
        var (phone, tablet) = (Add("phone"), Add("tablet"));
        var codes = new List<string>();
        foreach (var device in all)
        {
            device.Person.Codes = codes;
            device.Sync.Questions = device.Person;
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
        var settings = new FakeSettings();
        var localization = new LocalizationService(settings);
        var check = new BackupCheck(new ContentCatalog());
        var equipment = new EquipmentService(data);
        var plans = new PlanService(new ContentCatalog(), data, new WorkoutFactory(new ExerciseService(new ContentCatalog(), localization), localization), time);
        var sharing = new SharingService(plans, equipment, files, files, check, localization);
        var sync = new SyncService(nearby, data, check, new WorkoutRunner(new FakeTicker(), time, new SilentCues()), new NoReminders(), new FakeScheduler(), sharing, settings, new SettingsTransfer(settings, localization), time);
        var device = new Device(data, nearby, sync, time, settings, sharing, plans, new Person());
        all.Add(device);
        return device;
    }

    private sealed record Device(LiteDbRepository Data, NearbyService Nearby, SyncService Sync, FakeTime Time, FakeSettings Settings, SharingService Sharing, PlanService Plans, Person Person);

    private sealed class Person : ISyncQuestions
    {
        public List<string> Codes { get; set; } = [];
        public Func<string, string, CancellationToken, Task<bool>> Answer { get; set; } = (_, _, _) => Task.FromResult(true);

        public Task<bool> ConfirmNumberAsync(PairingRequest request, CancellationToken cancellation)
        {
            lock (Codes)
            {
                Codes.Add(request.Code);
            }

            return Task.FromResult(true);
        }

        public Task<bool> ConfirmSyncAsync(string deviceName, SyncMode mode, SyncParts parts, CancellationToken cancellation) => Answer(deviceName, $"{mode} {parts}", cancellation);

        public Task<bool> ConfirmShareAsync(string deviceName, SharedContent content, CancellationToken cancellation) => Answer(deviceName, "share", cancellation);
    }

    /// <summary>What one device saves is what the next one opens.</summary>
    private sealed class FakeFiles : IBackupFiles, IShareSheet
    {
        public string Name { get; private set; } = string.Empty;
        public byte[] Content { get; set; } = [];

        public Task<bool> SaveAsync(string fileName, byte[] content)
        {
            (Name, Content) = (fileName, content);
            return Task.FromResult(true);
        }

        public Task ShareAsync(string title, string fileName, byte[] content) => SaveAsync(fileName, content);

        public Task<Stream?> OpenAsync() => Task.FromResult<Stream?>(new MemoryStream(Content));
    }

    private sealed class FakeScheduler : INotificationScheduler
    {
        public Task<bool> RequestPermissionAsync() => Task.FromResult(true);
        public Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications) => Task.CompletedTask;
    }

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
