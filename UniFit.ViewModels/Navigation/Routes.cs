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
    public const string Support = "SupportPage";
    public const string Licenses = "LicensesPage";
    public const string License = "LicensePage";

    /// <summary>The plans tab; closes everything that was opened above it.</summary>
    public const string PlansRoot = "//plans";

    public const string TodayRoot = "//today";

    public const string EquipmentRoot = "//equipment";

    public const string ProfileRoot = "//profile";

    /// <summary>Opens <see cref="PlanDetail"/> with the plan that is not saved yet.</summary>
    public const string DraftId = "draft";

    private const string IdParameter = "id";
    private const string LookParameter = "look";
    private const string SuggestParameter = "suggest";

    public static Task GoToAsync(this INavigationService navigation, string route) =>
        navigation.ShellNavigationTo(route, new Dictionary<string, object>());

    public static Task GoToAsync(this INavigationService navigation, string route, string id) =>
        navigation.ShellNavigationTo(route, new Dictionary<string, object> { { IdParameter, id } });

    /// <summary>
    /// Shows an exercise in the middle of something else. The page then offers nothing that leads away, because the
    /// unsaved plan below it would be lost.
    /// </summary>
    public static Task LookAtExerciseAsync(this INavigationService navigation, string id) =>
        navigation.ShellNavigationTo(ExerciseDetail, new Dictionary<string, object> { { IdParameter, id }, { LookParameter, true } });

    /// <summary>Whether the page was opened with <see cref="LookAtExerciseAsync"/>.</summary>
    public static bool IsOnlyLooking(this INavigationService navigation) => navigation.Parameters?.ContainsKey(LookParameter) == true;

    /// <summary>Opens the plan that <c>IPlanEditorService</c> holds.</summary>
    /// <param name="navigation">The navigation of the app.</param>
    /// <param name="isSuggesting">Starts with exercises for what the plan leaves out.</param>
    public static Task EditPlanAsync(this INavigationService navigation, bool isSuggesting) =>
        navigation.ShellNavigationTo(PlanEditor, isSuggesting ? new Dictionary<string, object> { { SuggestParameter, true } } : []);

    /// <summary>Whether the plan editor was opened to close gaps.</summary>
    public static bool IsSuggesting(this INavigationService navigation) => navigation.Parameters?.ContainsKey(SuggestParameter) == true;

    /// <summary>The id the page was opened with.</summary>
    public static string GetId(this INavigationService navigation) =>
        navigation.Parameters is { } parameters && parameters.TryGetValue(IdParameter, out var value) ? value as string ?? string.Empty : string.Empty;
}
