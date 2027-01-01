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
    public async Task StartAsync(Workout workout)
    {
        // A single exercise shows its weight right away. With several, it helps to lay everything out first.
        var ready = await WithWeightsAsync(workout);
        runner.Start(ready, needsPreparation: ready.IsCircuit && ready.Steps.Any(step => step.Kilograms is not null));
    }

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
            // A goal has already chosen its weight. Everything else continues from the last session.
            var planned = workout.Steps.First(step => step.ExerciseId == exercise.Id);
            var available = inventory.OptionsFor(exercise.Load);
            if (planned.Kilograms is { } chosen)
            {
                options[exercise.Id] = available.Count > 0 ? available : [new LoadOption(chosen, [])];
                continue;
            }

            if (available.Count == 0)
            {
                continue; // Still possible, but without a weight the app has nothing to suggest.
            }

            options[exercise.Id] = available;
            next[exercise.Id] = LoadProgression.Next(
                LoadHistory.Last(records, exercise.Id)?.ToSession(),
                planned.Amount,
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
}
