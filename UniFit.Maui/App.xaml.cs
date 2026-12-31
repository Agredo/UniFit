using AgredoApplication.Maui.Tutorial;
using UniFit.Maui.Views.Localization;
using UniFit.Maui.Views.Pages;
using UniFit.Services.Localization;
using UniFit.Services.Support;
using UniFit.Services.Sync;
using UniFit.Services.UniTracks;
using UniFit.ViewModels.Navigation;

namespace UniFit.Maui;

public partial class App : Application
{
    private readonly ISyncService sync;
    private readonly ISupporterService supporter;
    private readonly IUniTracksLink uniTracks;

    public App(ILocalizationService localization, TutorialHost tutorials, ISyncService sync, ISupporterService supporter, IUniTracksLink uniTracks)
    {
        this.sync = sync;
        this.supporter = supporter;
        this.uniTracks = uniTracks;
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
        Routing.RegisterRoute(Routes.Sync, typeof(SyncPage));
        Routing.RegisterRoute(Routes.Support, typeof(SupportPage));
        Routing.RegisterRoute(Routes.Licenses, typeof(LicensesPage));
        Routing.RegisterRoute(Routes.License, typeof(LicensePage));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell()) { Title = "UniFit" };

        // Phones cut the connections of an app in the background, so it must not pretend to be there.
        window.Stopped += async (_, _) => await sync.PauseAsync();
        window.Resumed += async (_, _) => await sync.ResumeAsync();
        window.Created += async (_, _) => await supporter.CatchUpAsync();

        // A finished workout is passed on right away. This is for all other changes: deleted, synced or restored workouts.
        window.Created += async (_, _) => await uniTracks.RefreshAsync();
        window.Deactivated += async (_, _) => await uniTracks.RefreshAsync();
        return window;
    }
}
