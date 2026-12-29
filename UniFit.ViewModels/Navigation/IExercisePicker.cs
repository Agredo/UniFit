using AgredoApplication.MVVM.Services.Abstractions.Navigation;

namespace UniFit.ViewModels.Navigation;

/// <summary>Opens the exercise list and waits for a choice.</summary>
public interface IExercisePicker
{
    /// <summary>Only exercises that make sense as a goal.</summary>
    bool IsForGoal { get; }

    /// <returns>The chosen exercise id, or null when the user went back.</returns>
    Task<string?> PickAsync(bool isForGoal = false);

    void Complete(string? exerciseId);
}

public sealed class ExercisePicker(INavigationService navigation) : IExercisePicker
{
    private TaskCompletionSource<string?>? pending;

    public bool IsForGoal { get; private set; }

    public async Task<string?> PickAsync(bool isForGoal = false)
    {
        IsForGoal = isForGoal;
        pending?.TrySetResult(null);
        var current = pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await navigation.GoToAsync(Routes.ExercisePicker);
        return await current.Task;
    }

    public void Complete(string? exerciseId) => pending?.TrySetResult(exerciseId);
}
