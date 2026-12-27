using AgredoApplication.Maui.Tutorial;
using UniFit.Maui.Views.Localization;
using UniFit.Maui.Views.Pages;
using UniFit.Services.Localization;
using UniFit.ViewModels.Navigation;

namespace UniFit.Maui;

public partial class App : Application
{
    public App(ILocalizationService localization, TutorialHost tutorials)
    {
        // Has to happen before any XAML with {loc:Translate} is loaded.
        Translations.Initialize(localization);
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
        tutorials.Attach(this);

        Routing.RegisterRoute(Routes.GoalEditor, typeof(GoalEditorPage));
        Routing.RegisterRoute(Routes.Workout, typeof(WorkoutPage));
        Routing.RegisterRoute(Routes.PlanDetail, typeof(PlanDetailPage));
        Routing.RegisterRoute(Routes.ExerciseDetail, typeof(ExerciseDetailPage));
        Routing.RegisterRoute(Routes.NewPlan, typeof(NewPlanPage));
        Routing.RegisterRoute(Routes.PlanEditor, typeof(PlanEditorPage));
        Routing.RegisterRoute(Routes.Source, typeof(SourcePage));
        Routing.RegisterRoute(Routes.Badges, typeof(BadgesPage));
        Routing.RegisterRoute(Routes.ExercisePicker, typeof(ExercisePickerPage));
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(new AppShell()) { Title = "UniFit" };
}
