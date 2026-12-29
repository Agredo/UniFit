using System.Globalization;
using System.Text.Json;
using UniFit.Data.Backup;
using UniFit.Data.Repository;
using UniFit.Services.Localization;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Training;

namespace UniFit.Services.Backup;

public sealed class BackupService(
    IRepository repository,
    IBackupFiles files,
    BackupCheck check,
    IAppSettings settings,
    ILocalizationService localization,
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
        backup.Settings = new BackupSettings
        {
            Language = settings.Language,
            Haptics = settings.Haptics,
            VoiceCues = settings.VoiceCues,
            ReadExercises = settings.ReadExercises,
            Figure = settings.Figure.ToString(),
        };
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
        Apply(backup.Settings);

        if (backup.Reminders.Any(reminder => reminder.IsEnabled))
        {
            await notifications.RequestPermissionAsync();
        }

        await reminders.RefreshAsync();
    }

    private void Apply(BackupSettings saved)
    {
        settings.Haptics = saved.Haptics ?? settings.Haptics;
        settings.VoiceCues = saved.VoiceCues ?? settings.VoiceCues;
        settings.ReadExercises = saved.ReadExercises ?? settings.ReadExercises;
        if (Enum.TryParse<FigureStyle>(saved.Figure, out var figure) && Enum.IsDefined(figure))
        {
            settings.Figure = figure;
        }

        if (saved.Language is { } language && (language.Length == 0 || localization.SupportedLanguages.Contains(language)))
        {
            localization.SetLanguage(language);
        }
    }
}
