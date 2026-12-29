using UniFit.Data.Backup;
using UniFit.Data.Content;

namespace UniFit.Services.Backup;

/// <summary>
/// The app relies on what it wrote itself. Data from outside gets checked for everything that would otherwise stop a
/// page from opening.
/// </summary>
public sealed class BackupCheck(IContentCatalog content)
{
    /// <exception cref="BackupException">The data cannot be used.</exception>
    public void Check(BackupContent backup)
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
}
