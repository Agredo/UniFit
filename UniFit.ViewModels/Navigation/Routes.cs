using AgredoApplication.MVVM.Services.Abstractions.Navigation;

namespace UniFit.ViewModels.Navigation;

public static class Routes
{
    public const string GoalEditor = "GoalEditorPage";
    public const string Workout = "WorkoutPage";
    public const string PlanDetail = "PlanDetailPage";
    public const string ExerciseDetail = "ExerciseDetailPage";

    private const string IdParameter = "id";

    public static Task GoToAsync(this INavigationService navigation, string route) =>
        navigation.ShellNavigationTo(route, new Dictionary<string, object>());

    public static Task GoToAsync(this INavigationService navigation, string route, string id) =>
        navigation.ShellNavigationTo(route, new Dictionary<string, object> { { IdParameter, id } });

    /// <summary>The id the page was opened with.</summary>
    public static string GetId(this INavigationService navigation) =>
        navigation.Parameters is { } parameters && parameters.TryGetValue(IdParameter, out var value) ? value as string ?? string.Empty : string.Empty;
}
