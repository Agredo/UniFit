using AgredoApplication.MVVM.Services.Abstractions.Navigation;

namespace UniFit.ViewModels.Navigation;

/// <summary>Opens the exercise list and waits for a choice.</summary>
public interface IExercisePicker
{
    /// <returns>The chosen exercise id, or null when the user went back.</returns>
    Task<string?> PickAsync();

    void Complete(string? exerciseId);
}

public sealed class ExercisePicker(INavigationService navigation) : IExercisePicker
{
    private TaskCompletionSource<string?>? pending;

    public async Task<string?> PickAsync()
    {
        pending?.TrySetResult(null);
        var current = pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await navigation.GoToAsync(Routes.ExercisePicker);
        return await current.Task;
    }

    public void Complete(string? exerciseId) => pending?.TrySetResult(exerciseId);
}
