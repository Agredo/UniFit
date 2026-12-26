using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;

namespace UniFit.Services.Training;

public sealed class WorkoutStarter(
    IWorkoutRunner runner,
    IWorkoutFactory workouts,
    IWorkoutLogService log,
    IEquipmentService equipment,
    IExerciseService exercises) : IWorkoutStarter
{
    public async Task StartAsync(Workout workout) => runner.Start(await WithWeightsAsync(workout));

    public Task StartExerciseAsync(string exerciseId) => StartAsync(workouts.FromExercise(exerciseId));

    public async Task<Workout> WithWeightsAsync(Workout workout)
    {
        var loaded = workout.Steps.Select(step => exercises.Get(step.ExerciseId)).Where(exercise => exercise.Load != LoadKind.None).Distinct().ToList();
        if (loaded.Count == 0)
        {
            return workout;
        }

        var inventory = await equipment.GetInventoryAsync();
        var records = await log.GetAllAsync();
        var options = new Dictionary<string, IReadOnlyList<LoadOption>>();
        var next = new Dictionary<string, NextLoad>();
        foreach (var exercise in loaded)
        {
            var available = inventory.OptionsFor(exercise.Load);
            if (available.Count == 0)
            {
                continue; // Still possible, but without a weight the app has nothing to suggest.
            }

            options[exercise.Id] = available;
            next[exercise.Id] = LoadProgression.Next(
                LastSession(records, exercise.Id),
                workout.Steps.First(step => step.ExerciseId == exercise.Id).Amount,
                exercise.Measure,
                available.Select(option => option.Kilograms).ToList());
        }

        return workout with
        {
            Loads = options,
            Steps = workout.Steps
                .Select(step => next.TryGetValue(step.ExerciseId, out var load) ? step with { Kilograms = load.Kilograms, Amount = load.Amount } : step)
                .ToList(),
        };
    }

    private static LoadedSession? LastSession(IReadOnlyList<WorkoutRecord> newestFirst, string exerciseId)
    {
        foreach (var record in newestFirst)
        {
            var sets = record.Sets.Where(set => set.ExerciseId == exerciseId && set is { Kilograms: not null, Done: > 0 }).ToList();
            if (sets.Count > 0)
            {
                // The weight can change during a workout. The last one is what the user settled on.
                var weight = sets[^1].Kilograms!.Value;
                return new LoadedSession(weight, sets.Where(set => set.Kilograms == weight).Select(set => set.Done).ToList(), record.Effort);
            }
        }

        return null;
    }
}
