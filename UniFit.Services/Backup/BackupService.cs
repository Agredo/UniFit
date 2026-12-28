using System.Globalization;
using System.Text.Json;
using UniFit.Data.Backup;
using UniFit.Data.Content;
using UniFit.Data.Repository;
using UniFit.Models;
using UniFit.Models.Equipment;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Localization;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Training;

namespace UniFit.Services.Backup;

public sealed class BackupService(
    IRepository repository,
    IBackupFiles files,
    IContentCatalog content,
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
        var backup = new BackupContent
        {
            App = BackupContent.AppName,
            Format = BackupContent.CurrentFormat,
            CreatedAt = now,
            Settings = new BackupSettings
            {
                Language = settings.Language,
                Haptics = settings.Haptics,
                VoiceCues = settings.VoiceCues,
                ReadExercises = settings.ReadExercises,
                Figure = settings.Figure.ToString(),
            },
            Workouts = await AllAsync<WorkoutRecord>(),
            Goals = await AllAsync<Goal>(),
            Plans = await AllAsync<UserPlan>(),
            ActivePlans = await AllAsync<ActivePlan>(),
            Profiles = await AllAsync<UserProfile>(),
            Weights = await AllAsync<WeightEntry>(),
            Equipment = await AllAsync<EquipmentItem>(),
            Reminders = await AllAsync<Reminder>(),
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

        Check(backup);
        return backup;
    }

    public async Task RestoreAsync(BackupContent backup)
    {
        Check(backup);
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

    // The app relies on what it wrote itself. A file from outside gets checked for everything that would
    // otherwise stop a page from opening.
    private void Check(BackupContent backup)
    {
        if (backup.App != BackupContent.AppName || backup.Format < 1)
        {
            throw new BackupException(BackupProblem.Unreadable);
        }

        if (backup.Format > BackupContent.CurrentFormat)
        {
            throw new BackupException(BackupProblem.TooNew);
        }

        if (backup.Entities.Any(entity => entity.Id == Guid.Empty) || !HasValidValues(backup))
        {
            throw new BackupException(BackupProblem.Unreadable);
        }

        var known = content.Exercises.Select(exercise => exercise.Id).ToHashSet();
        if (!ExercisesOf(backup).All(known.Contains))
        {
            throw new BackupException(BackupProblem.TooNew);
        }
    }

    private static bool HasValidValues(BackupContent backup) =>
        backup.Workouts.All(workout => IsDay(workout.Day))
        && backup.Goals.All(goal => IsDay(goal.CreatedDay) && IsDay(goal.LastBuildDay ?? 0) && IsDay(goal.ReachedDay ?? 0) && goal.Target > 0)
        && backup.Plans.All(plan => plan.Plan is { DaysPerWeek: > 0, Workouts.Count: > 0 }
            && plan.Plan.Workouts.All(workout => workout.Items.Count > 0))
        && backup.ActivePlans.All(plan => IsDay(plan.StartedDay) && IsDay(plan.LastWorkoutDay ?? 0) && plan.CompletedWorkouts >= 0)
        && backup.Weights.All(weight => IsDay(weight.Day))
        && backup.Reminders.All(reminder => IsTime(reminder.Hour, reminder.Minute)
            && reminder.DayTimes.All(time => IsTime(time.Hour, time.Minute)));

    private static bool IsTime(int hour, int minute) => hour is >= 0 and < 24 && minute is >= 0 and < 60;

    private static bool IsDay(int day) => day >= 0 && day <= DateOnly.MaxValue.DayNumber;

    private static IEnumerable<string> ExercisesOf(BackupContent backup) =>
    [
        .. backup.Workouts.SelectMany(workout => workout.Sets).Select(set => set.ExerciseId),
        .. backup.Goals.SelectMany(goal => new[] { goal.ExerciseId, goal.TrainingExerciseId }),
        .. backup.Plans.SelectMany(plan => plan.Plan.Workouts).SelectMany(workout => workout.Items).Select(item => item.ExerciseId),
    ];

    private async Task<List<TEntity>> AllAsync<TEntity>() where TEntity : class, IEntity =>
        [.. await repository.GetAllAsync<TEntity>()];
}
