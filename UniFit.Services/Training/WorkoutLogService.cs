using UniFit.Data.Repository;
using UniFit.Models.Training;
using UniFit.Services.Time;

namespace UniFit.Services.Training;

public sealed class WorkoutLogService(IRepository repository, TimeProvider time) : IWorkoutLogService
{
    private const int DaysPerWeek = 7;

    public Task AddAsync(WorkoutRecord record) => repository.SaveAsync(record);

    public Task DeleteAsync(Guid id) => repository.DeleteAsync<WorkoutRecord>(id);

    public async Task<IReadOnlyList<WorkoutRecord>> GetAllAsync() =>
        (await repository.GetAllAsync<WorkoutRecord>()).OrderByDescending(r => r.FinishedAtUnixSeconds).ToList();

    public async Task<int> GetDoneAsync(DateOnly day, string exerciseId, Guid goalId) =>
        (await repository.GetAllAsync<WorkoutRecord>())
            .Where(record => record.Day == day.DayNumber && record.GoalId == goalId)
            .SelectMany(record => record.Sets)
            .Where(set => set.ExerciseId == exerciseId)
            .Sum(set => set.Done);

    public async Task<TrainingStats> GetStatsAsync(int weeks)
    {
        var records = await repository.GetAllAsync<WorkoutRecord>();
        var today = time.Today();
        var days = records.Select(record => record.Day).ToHashSet();

        return new TrainingStats(
            CurrentStreak(days, today.DayNumber),
            BestStreak(days),
            records.Count,
            (int)Math.Round(records.Sum(record => record.DurationSeconds) / 60d),
            PerWeek(records, today, weeks));
    }

    // Today still counts as open, so an untrained today does not break the streak yet.
    private static int CurrentStreak(HashSet<int> days, int today)
    {
        var day = days.Contains(today) ? today : today - 1;
        var streak = 0;
        while (days.Contains(day--))
        {
            streak++;
        }

        return streak;
    }

    private static int BestStreak(HashSet<int> days)
    {
        var best = 0;
        foreach (var start in days.Where(day => !days.Contains(day - 1)))
        {
            var length = 1;
            while (days.Contains(start + length))
            {
                length++;
            }

            best = Math.Max(best, length);
        }

        return best;
    }

    private static int[] PerWeek(IReadOnlyList<WorkoutRecord> records, DateOnly today, int weeks)
    {
        var firstMonday = today.MondayNumber() - ((weeks - 1) * DaysPerWeek);
        var result = new int[weeks];
        foreach (var record in records.Where(record => record.Day >= firstMonday && record.Day <= today.DayNumber))
        {
            result[(record.Day - firstMonday) / DaysPerWeek]++;
        }

        return result;
    }
}
