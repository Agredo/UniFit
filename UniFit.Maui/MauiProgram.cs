using AgredoApplication.Maui.AppBridge;
using AgredoApplication.Maui.Nearby;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.SportScience.Estimation;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using UniFit.Data.Content;
using UniFit.Data.Repository;
using UniFit.Maui.Controls.Figure;
using UniFit.Maui.Controls.Figure.Skia;
using UniFit.Maui.Services.Reminders;
using UniFit.Maui.Services.Speech;
using UniFit.Maui.Services.Time;
using UniFit.Maui.Views.Pages;
using UniFit.Motion;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Feedback;
using UniFit.Services.Gamification;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Profile;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Statistics;
using UniFit.Services.Support;
using UniFit.Services.Sync;
using UniFit.Services.Time;
using UniFit.Services.Training;
using UniFit.Services.UniTracks;
using UniFit.ViewModels.Navigation;
using UniFit.ViewModels.Pages;

namespace UniFit.Maui;

public static class MauiProgram
{
    private const string DatabaseName = "unifit.db";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseSkiaSharp()
            .UseUniFitGuidance()
            .UseAgredoNearby("_unifit._tcp")
            .UseAgredoAppBridge(AppLink.UniFit, options => options.AppleGroup = AppLink.AppleGroup)
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        RegisterAgredoServices(builder.Services);
        RegisterData(builder.Services);
        RegisterUniFitServices(builder.Services);
        RegisterControls(builder.Services);
        RegisterPages(builder.Services);
#if FIGURE3D
        UniFit.Maui.Figure3D.FigureSetup.UseFigure3D(builder);
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    // The implementation types share their names with MAUI types, hence the full names.
    private static void RegisterAgredoServices(IServiceCollection services)
    {
        services.AddSingleton<INavigationService, AgredoApplication.MVVM.Services.Maui.Navigation.NavigationService>();
        services.AddSingleton<IDialogService, AgredoApplication.MVVM.Services.Maui.UI.DialogService>();
        services.AddSingleton<AgredoApplication.MVVM.Services.Abstractions.Storage.IPreferences, AgredoApplication.MVVM.Services.Maui.Storage.Preferences>();
        services.AddSingleton<AgredoApplication.MVVM.Services.Abstractions.Application.IHapticFeedback, AgredoApplication.MVVM.Services.Maui.Application.HapticFeedback>();
        services.AddSingleton<AgredoApplication.MVVM.Services.Abstractions.Application.IBrowser, AgredoApplication.MVVM.Services.Maui.Application.Browser>();
        services.AddSingleton<AgredoApplication.MVVM.Services.Abstractions.Application.ILauncher, AgredoApplication.MVVM.Services.Maui.Application.Launcher>();
    }

    private static void RegisterData(IServiceCollection services)
    {
        services.AddSingleton<ContentCatalog>();
        services.AddSingleton<IContentCatalog>(provider => provider.GetRequiredService<ContentCatalog>());
        services.AddSingleton<IMotionCatalog>(provider => provider.GetRequiredService<ContentCatalog>());
        services.AddSingleton<IRepository>(_ => new LiteDbRepository(Path.Combine(FileSystem.AppDataDirectory, DatabaseName)));
    }

    private static void RegisterUniFitServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITicker, DispatcherTicker>();
        services.AddSingleton<IAppSettings, AppSettings>();
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IDisplayTextService, DisplayTextService>();
        services.AddSingleton<IExerciseService, ExerciseService>();
        services.AddSingleton<IProgressionService, ProgressionService>();
        services.AddSingleton<IWorkoutLogService, WorkoutLogService>();
        services.AddSingleton<IWeightProgressionService, WeightProgressionService>();
        services.AddSingleton<IGoalService, GoalService>();
        services.AddSingleton<IWorkoutFactory, WorkoutFactory>();
        services.AddSingleton<IPlanService, PlanService>();
        services.AddSingleton<IWorkoutPlanner, WorkoutPlanner>();
        services.AddSingleton<IWorkoutTimeEstimator, WorkoutTimeEstimator>();
        services.AddSingleton<IPlanAnalyzer, PlanAnalyzer>();
        services.AddSingleton<IPlanGapService, PlanGapService>();
        services.AddSingleton<IPlanSuggestionService, PlanSuggestionService>();
        services.AddSingleton<IPlanEditorService, PlanEditorService>();
        services.AddSingleton<INotificationScheduler, NotificationScheduler>();
        services.AddSingleton<IReminderService, ReminderService>();
        services.AddSingleton<IProfileService, ProfileService>();
        services.AddSingleton<UniFit.Services.Backup.IBackupFiles, UniFit.Maui.Services.Backup.BackupFiles>();
        services.AddSingleton<UniFit.Services.Backup.BackupCheck>();
        services.AddSingleton<SettingsTransfer>();
        services.AddSingleton<SupportMemory>();
#if ANDROID
        services.AddSingleton<ISupportStore, NoSupportStore>();
#else
        services.AddSingleton<ISupportStore, UniFit.Maui.Services.Support.SupportStore>();
#endif
        services.AddSingleton<ISupporterService, SupporterService>();
        services.AddSingleton<IUniTracksLink, UniTracksLink>();
        services.AddSingleton<UniFit.Services.Licenses.ILicenseService, UniFit.Services.Licenses.LicenseService>();
        services.AddSingleton<UniFit.Services.Sharing.IShareSheet, UniFit.Maui.Services.Sharing.ShareSheet>();
        services.AddSingleton<UniFit.Services.Sharing.ISharingService, UniFit.Services.Sharing.SharingService>();
        services.AddSingleton<UniFit.ViewModels.Sharing.ShareFlow>();
        services.AddSingleton<UniFit.ViewModels.Plans.PlanFlow>();
        services.AddSingleton<ISyncService, SyncService>();
        services.AddSingleton<UniFit.Services.Backup.IBackupService, UniFit.Services.Backup.BackupService>();
        services.AddSingleton<IStatisticsService, StatisticsService>();
        services.AddSingleton<IGamificationService, GamificationService>();
        services.AddSingleton(EstimationEngine.CreateDefault());
        services.AddSingleton<ISpeechOutput, DeviceSpeechOutput>(); // The only line to change for another voice.
        services.AddSingleton<ICueService, CueService>();
        services.AddTransient<IGuideReader, GuideReader>();
        services.AddSingleton<IWorkoutRunner, WorkoutRunner>();
        services.AddSingleton<IEquipmentService, EquipmentService>();
        services.AddSingleton<IWorkoutStarter, WorkoutStarter>();
        services.AddSingleton<IWorkoutCompletionService, WorkoutCompletionService>();
        services.AddSingleton<IStarterPlans, StarterPlans>();
        services.AddSingleton<WelcomeFlow>();
        services.AddSingleton<IWelcomeService, WelcomeService>();
        services.AddSingleton<IGoalFormPresenter, GoalFormPresenter>();
        services.AddSingleton<ITodayPresenter, TodayPresenter>();
        services.AddSingleton<IProgressPresenter, ProgressPresenter>();
        services.AddSingleton<IEquipmentPresenter, EquipmentPresenter>();
        services.AddSingleton<IProfilePresenter, ProfilePresenter>();
        services.AddSingleton<ICatalogPresenter, CatalogPresenter>();
        services.AddSingleton<IGuidePresenter, GuidePresenter>();
        services.AddSingleton<IWorkoutPresenter, WorkoutPresenter>();
    }

    private static void RegisterControls(IServiceCollection services)
    {
        // Replaced by UseFigure3D where the app is built with a 3D engine.
        services.AddSingleton<IFigureSupport, FlatFigures>();
        services.AddSingleton<IFigureRendererFactory>(provider => new SkiaFigureRendererFactory(() => provider.GetRequiredService<ISupporterService>().HasGoldenFigure));
    }

    private sealed class FlatFigures : IFigureSupport
    {
        public bool Has3D => false;
    }

    private static void RegisterPages(IServiceCollection services)
    {
        services.AddTransient<TodayPage>().AddTransient<TodayPageViewModel>();
        services.AddTransient<GoalEditorPage>().AddTransient<GoalEditorPageViewModel>();
        services.AddTransient<WorkoutPage>().AddTransient<WorkoutPageViewModel>();
        services.AddTransient<PlansPage>().AddTransient<PlansPageViewModel>();
        services.AddTransient<PlanDetailPage>().AddTransient<PlanDetailPageViewModel>();
        services.AddTransient<ExercisesPage>().AddTransient<ExercisesPageViewModel>();
        services.AddTransient<ExerciseDetailPage>().AddTransient<ExerciseDetailPageViewModel>();
        services.AddTransient<SourcePage>().AddTransient<SourcePageViewModel>();
        services.AddTransient<ProgressPage>().AddTransient<ProgressPageViewModel>();
        services.AddTransient<BadgesPage>().AddTransient<BadgesPageViewModel>();
        services.AddTransient<EquipmentPage>().AddTransient<EquipmentPageViewModel>();
        services.AddTransient<ProfilePage>().AddTransient<ProfilePageViewModel>();
        services.AddTransient<SettingsPage>().AddTransient<SettingsPageViewModel>();
        services.AddSingleton<IExercisePicker, ExercisePicker>();
        services.AddTransient<NewPlanPage>().AddTransient<NewPlanPageViewModel>();
        services.AddTransient<PlanEditorPage>().AddTransient<PlanEditorPageViewModel>();
        services.AddTransient<ExercisePickerPage>().AddTransient<ExercisePickerPageViewModel>();
        services.AddTransient<RemindersPage>().AddTransient<RemindersPageViewModel>();
        services.AddTransient<SyncPage>().AddTransient<SyncPageViewModel>();
        services.AddTransient<SciencePage>().AddTransient<SciencePageViewModel>();
        services.AddTransient<SupportPage>().AddTransient<SupportPageViewModel>();
        services.AddTransient<LicensesPage>().AddTransient<LicensesPageViewModel>();
        services.AddTransient<LicensePage>().AddTransient<LicensePageViewModel>();
    }
}
