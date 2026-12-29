using UniFit.Models.Training;

namespace UniFit.Services.Training;

public sealed record TrainingStats(int CurrentStreak, int BestStreak, int TotalWorkouts, int TotalMinutes, IReadOnlyList<int> WorkoutsPerWeek);

public interface IWorkoutLogService
{
    Task AddAsync(WorkoutRecord record);

    /// <summary>Removes a workout. Statistics, points and badges follow by themselves, goals and plans keep their state.</summary>
    Task DeleteAsync(Guid id);

    /// <summary>All workouts, newest first.</summary>
    Task<IReadOnlyList<WorkoutRecord>> GetAllAsync();

    /// <summary>Repetitions or seconds of a day, no matter which workout they came from.</summary>
    Task<int> GetDoneAsync(DateOnly day, string exerciseId);

    /// <param name="weeks">How many weeks <see cref="TrainingStats.WorkoutsPerWeek"/> covers, oldest first.</param>
    Task<TrainingStats> GetStatsAsync(int weeks);
}
