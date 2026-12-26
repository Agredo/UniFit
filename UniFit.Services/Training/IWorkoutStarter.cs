using UniFit.Models.Training;

namespace UniFit.Services.Training;

/// <summary>Starts workouts with the right weights.</summary>
public interface IWorkoutStarter
{
    Task StartAsync(Workout workout);

    /// <summary>Three sets of one exercise, for training without a plan.</summary>
    Task StartExerciseAsync(string exerciseId);

    /// <summary>Fills in weight and amount of every exercise with weights, based on the last sessions.</summary>
    Task<Workout> WithWeightsAsync(Workout workout);
}
