using AgredoApplication.AppBridge;
using UniFit.Models.Training;
using UniFit.Services.Settings;
using UniFit.Services.Training;
using UniFit.Services.UniTracks;
using Xunit;

namespace UniFit.Tests;

public sealed class UniTracksTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("bridge").FullName;
    private readonly MemoryRepository repository = new();
    private readonly FakeSettings settings = new();
    private readonly AppBridgeService uniTracks;
    private readonly UniTracksLink link;

    public UniTracksTests()
    {
        var time = new FakeTime();
        uniTracks = Open(AppLink.UniTracks);
        link = new UniTracksLink(Open(AppLink.UniFit), new WorkoutLogService(repository, time), settings, time);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task Nothing_leaves_the_app_until_it_is_switched_on()
    {
        await repository.SaveAsync(Create());
        await link.RefreshAsync();
        Assert.Null(await ReadAsync());

        await link.SwitchAsync(true);
        Assert.Single((await ReadAsync())!);

        await link.SwitchAsync(false);
        Assert.Null(await ReadAsync());
    }

    [Fact]
    public async Task The_switch_only_shows_up_with_UniTracks()
    {
        Assert.False(await link.IsAvailableAsync());

        await uniTracks.AnnounceAsync();

        Assert.True(await link.IsAvailableAsync());
    }

    [Fact]
    public async Task New_and_deleted_workouts_are_passed_on()
    {
        await link.SwitchAsync(true);
        var (first, second) = (Create(), Create());
        await repository.SaveAsync(first);
        await repository.SaveAsync(second);
        await link.RefreshAsync();
        Assert.Equal(2, (await ReadAsync())!.Count);

        await repository.DeleteAsync<WorkoutRecord>(first.Id);
        await link.RefreshAsync();
        Assert.Equal(second.Id, Assert.Single((await ReadAsync())!).Id);
    }

    [Theory]
    [InlineData(1500, 1200, 1500)]
    [InlineData(2400, 1200, 2400)]
    [InlineData(7200, 1200, 1200)] // Left open for two hours.
    [InlineData(7200, 0, 7200)] // Older records have no estimate.
    public async Task A_forgotten_workout_counts_as_long_as_it_should_take(int duration, int estimated, int shared)
    {
        await repository.SaveAsync(Create(duration, estimated));
        await link.SwitchAsync(true);

        Assert.Equal(shared, Assert.Single((await ReadAsync())!).Seconds);
    }

    /// <summary>UniTracks reads exactly this. A test over there checks the same names.</summary>
    [Fact]
    public async Task The_format_is_the_one_UniTracks_reads()
    {
        var record = Create();
        await repository.SaveAsync(record);
        await link.SwitchAsync(true);

        var json = File.ReadAllText(Path.Combine(folder, "com.agredoapplication.unifit", "workouts.json"));

        Assert.StartsWith("""{"format":1,"publishedAt":""", json);
        Assert.Contains($$"""{"id":"{{record.Id}}","finishedAt":"2026-12-31T""", json);
        Assert.EndsWith(""","seconds":1800}]}""", json);
    }

    private static WorkoutRecord Create(int duration = 1800, int estimated = 1700) => new()
    {
        FinishedAtUnixSeconds = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(),
        DurationSeconds = duration,
        EstimatedSeconds = estimated,
    };

    private async Task<IReadOnlyList<SharedWorkout>?> ReadAsync() => (await uniTracks.ReadAsync(AppLink.Workouts, AppLink.UniFit))?.Items;

    private AppBridgeService Open(string appId) => new(appId, new FolderBridgeStore(appId, folder));
}
