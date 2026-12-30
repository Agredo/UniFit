using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using UniFit.Models.Exercises;

namespace UniFit.ViewModels.Navigation;

/// <summary>Opens the exercise list and waits for a choice.</summary>
public interface IExercisePicker
{
    /// <summary>Only exercises that make sense as a goal.</summary>
    bool IsForGoal { get; }

    /// <summary>What the list is limited to at first, or empty.</summary>
    IReadOnlyList<Muscle> Muscles { get; }

    /// <summary>What the plan that is being edited leaves out.</summary>
    IReadOnlyList<Muscle> Missing { get; }

    /// <returns>The chosen exercise id, or null when the user went back.</returns>
    Task<string?> PickAsync(bool isForGoal = false, IReadOnlyList<Muscle>? muscles = null, IReadOnlyList<Muscle>? missing = null);

    void Complete(string? exerciseId);
}

public sealed class ExercisePicker(INavigationService navigation) : IExercisePicker
{
    private TaskCompletionSource<string?>? pending;

    public bool IsForGoal { get; private set; }

    public IReadOnlyList<Muscle> Muscles { get; private set; } = [];

    public IReadOnlyList<Muscle> Missing { get; private set; } = [];

    public async Task<string?> PickAsync(bool isForGoal = false, IReadOnlyList<Muscle>? muscles = null, IReadOnlyList<Muscle>? missing = null)
    {
        IsForGoal = isForGoal;
        Muscles = muscles ?? [];
        Missing = missing ?? [];
        pending?.TrySetResult(null);
        var current = pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await navigation.GoToAsync(Routes.ExercisePicker);
        return await current.Task;
    }

    public void Complete(string? exerciseId) => pending?.TrySetResult(exerciseId);
}
