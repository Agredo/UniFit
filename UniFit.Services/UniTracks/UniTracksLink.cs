using System.Diagnostics;
using AgredoApplication.AppBridge;
using UniFit.Models.Training;
using UniFit.Services.Settings;
using UniFit.Services.Training;

namespace UniFit.Services.UniTracks;

public sealed class UniTracksLink(IAppBridge bridge, IWorkoutLogService log, IAppSettings settings, TimeProvider time) : IUniTracksLink
{
    // Long breaks are fine. Whoever takes more than twice as long has left the workout open.
    private const int LeftOpenFactor = 2;

    public bool IsOn => settings.SharesWithUniTracks;

    public async Task<bool> IsAvailableAsync() =>
        bridge.IsAvailable && (IsOn || await bridge.FindAsync(AppLink.UniTracks) is not null);

    public async Task SwitchAsync(bool isOn)
    {
        settings.SharesWithUniTracks = isOn;
        await UpdateAsync();
    }

    public Task RefreshAsync() => IsOn ? UpdateAsync() : Task.CompletedTask;

    private async Task UpdateAsync()
    {
        try
        {
            if (IsOn)
            {
                await bridge.PublishAsync(AppLink.Workouts, (await log.GetAllAsync()).Select(ToShared));
            }
            else
            {
                await bridge.WithdrawAsync(AppLink.Workouts);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Nothing passed on to UniTracks: {exception}");
        }
    }

    private SharedWorkout ToShared(WorkoutRecord record) => new(
        record.Id,
        TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(record.FinishedAtUnixSeconds), time.LocalTimeZone),
        record.EstimatedSeconds > 0 && record.DurationSeconds > LeftOpenFactor * record.EstimatedSeconds ? record.EstimatedSeconds : record.DurationSeconds);
}
