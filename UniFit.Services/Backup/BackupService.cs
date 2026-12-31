using System.Globalization;
using System.Text.Json;
using UniFit.Data.Backup;
using UniFit.Data.Repository;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Support;
using UniFit.Services.Training;

namespace UniFit.Services.Backup;

public sealed class BackupService(
    IRepository repository,
    IBackupFiles files,
    BackupCheck check,
    SettingsTransfer settings,
    SupportMemory support,
    IWorkoutRunner runner,
    INotificationScheduler notifications,
    IReminderService reminders,
    TimeProvider time) : IBackupService
{
    public async Task<bool> ExportAsync()
    {
        var now = time.GetLocalNow();
        var backup = BackupContent.From((await repository.ReadAllAsync()).Entities);
        backup.CreatedAt = now;
        backup.Settings = settings.Read();
        backup.Support = support.Read();
        var name = string.Create(CultureInfo.InvariantCulture, $"UniFit-{now:yyyy-MM-dd-HHmm}.json");
        return await files.SaveAsync(name, backup.ToJson());
    }

    public async Task<BackupContent?> OpenAsync()
    {
        await using var stream = await files.OpenAsync();
        if (stream is null)
        {
            return null;
        }

        BackupContent backup;
        try
        {
            backup = await BackupContent.ReadAsync(stream);
        }
        catch (JsonException exception)
        {
            throw new BackupException(BackupProblem.Unreadable, exception);
        }

        check.Check(backup);
        return backup;
    }

    public async Task RestoreAsync(BackupContent backup)
    {
        check.Check(backup);
        await repository.ReplaceAllAsync(backup.Entities);

        // A running workout belongs to goals and plans that may be gone now.
        runner.Cancel();
        settings.Apply(backup.Settings);
        support.Take(backup.Support);

        if (backup.Reminders.Any(reminder => reminder.IsEnabled))
        {
            await notifications.RequestPermissionAsync();
        }

        await reminders.RefreshAsync();
    }
}
