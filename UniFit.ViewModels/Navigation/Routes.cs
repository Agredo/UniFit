using AgredoApplication.MVVM.Services.Abstractions.Navigation;

namespace UniFit.ViewModels.Navigation;

public static class Routes
{
    public const string GoalEditor = "GoalEditorPage";
    public const string Workout = "WorkoutPage";
    public const string PlanDetail = "PlanDetailPage";
    public const string ExerciseDetail = "ExerciseDetailPage";

    public const string NewPlan = "NewPlanPage";
    public const string PlanEditor = "PlanEditorPage";
    public const string Badges = "BadgesPage";
    public const string Source = "SourcePage";
    public const string ExercisePicker = "ExercisePickerPage";
    public const string Sync = "SyncPage";

    /// <summary>The plans tab; closes everything that was opened above it.</summary>
    public const string PlansRoot = "//plans";

    public const string TodayRoot = "//today";

    public const string EquipmentRoot = "//equipment";

    public const string ProfileRoot = "//profile";

    private const string IdParameter = "id";

    public static Task GoToAsync(this INavigationService navigation, string route) =>
        navigation.ShellNavigationTo(route, new Dictionary<string, object>());

    public static Task GoToAsync(this INavigationService navigation, string route, string id) =>
        navigation.ShellNavigationTo(route, new Dictionary<string, object> { { IdParameter, id } });

    /// <summary>The id the page was opened with.</summary>
    public static string GetId(this INavigationService navigation) =>
        navigation.Parameters is { } parameters && parameters.TryGetValue(IdParameter, out var value) ? value as string ?? string.Empty : string.Empty;
}
