using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.WhatsNew;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Backup;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Settings;
using UniFit.Services.Support;
using UniFit.Services.UniTracks;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public sealed record LanguageOption(string Code, string Name);

public sealed record FigureOption(FigureStyle Style, string Name);

public partial class SettingsPageViewModel : PageViewModel
{
    private readonly IAppSettings settings;
    private readonly ILocalizationService localization;
    private readonly IWelcomeService welcome;
    private readonly INavigationService navigation;
    private readonly IFigureSupport figureSupport;
    private readonly IBackupService backups;
    private readonly IDialogService dialogs;
    private readonly ISupporterService supporter;
    private readonly IWhatsNewPresenter whatsNew;
    private readonly IUniTracksLink uniTracks;
    private bool isLoading;

    public SettingsPageViewModel(IAppSettings settings, ILocalizationService localization, IWelcomeService welcome, INavigationService navigation, IFigureSupport figureSupport, IBackupService backups, IDialogService dialogs, ISupporterService supporter, IWhatsNewPresenter whatsNew, IUniTracksLink uniTracks)
    {
        this.settings = settings;
        this.localization = localization;
        this.welcome = welcome;
        this.navigation = navigation;
        this.figureSupport = figureSupport;
        this.backups = backups;
        this.dialogs = dialogs;
        this.supporter = supporter;
        this.whatsNew = whatsNew;
        this.uniTracks = uniTracks;
    }

    [ObservableProperty]
    private IReadOnlyList<LanguageOption> languages = [];

    [ObservableProperty]
    private LanguageOption? selectedLanguage;

    /// <summary>Only a build with a 3D engine has something to choose from.</summary>
    public bool CanChooseFigure => figureSupport.Has3D;

    /// <summary>Why this device has no 3D figure.</summary>
    public string? FigureHint => !figureSupport.Has3D && figureSupport.Missing is var (needs, has)
        ? string.Format(localization["Settings_FigureNeeds"], needs, has)
        : null;

    public bool HasFigureHint => FigureHint is not null;

    /// <summary>Without a store there is only something to see for supporters, who got it from another device.</summary>
    public bool CanSupport => supporter.Store != StoreKind.None || supporter.IsSupporter;

    [ObservableProperty]
    private IReadOnlyList<FigureOption> figures = [];

    [ObservableProperty]
    private FigureOption? selectedFigure;

    [ObservableProperty]
    private bool onlineAccess;

    [ObservableProperty]
    private bool haptics;

    [ObservableProperty]
    private bool voiceCues;

    [ObservableProperty]
    private bool readExercises;

    [ObservableProperty]
    private bool readMistakes;

    /// <summary>Only people who have UniTracks see the switch.</summary>
    [ObservableProperty]
    private bool hasUniTracks;

    [ObservableProperty]
    private bool sharesWithUniTracks;

    public override async Task AppearingAsync()
    {
        isLoading = true;
        Languages = [new(string.Empty, localization["Settings_LanguageDevice"]), new("de", "Deutsch"), new("en", "English")];
        SelectedLanguage = Languages.FirstOrDefault(language => language.Code == settings.Language) ?? Languages[0];
        Figures =
        [
            new(FigureStyle.Male, localization["Settings_FigureMale"]),
            new(FigureStyle.Female, localization["Settings_FigureFemale"]),
            new(FigureStyle.Flat, localization["Settings_FigureFlat"]),
        ];
        SelectedFigure = Figures.FirstOrDefault(figure => figure.Style == settings.Figure) ?? Figures[0];
        OnPropertyChanged(nameof(FigureHint));
        OnPropertyChanged(nameof(CanSupport));
        OnlineAccess = settings.OnlineAccess;
        Haptics = settings.Haptics;
        VoiceCues = settings.VoiceCues;
        ReadExercises = settings.ReadExercises;
        ReadMistakes = settings.ReadMistakes;
        SharesWithUniTracks = uniTracks.IsOn;
        isLoading = false;
        HasUniTracks = await uniTracks.IsAvailableAsync();
    }

    /// <summary>The tour that follows is about the start page.</summary>
    [RelayCommand]
    private async Task ShowWelcomeAsync()
    {
        await welcome.ShowAgainAsync();
        await navigation.GoToAsync(Routes.TodayRoot);
    }

    [RelayCommand]
    private Task OpenSyncAsync() => navigation.GoToAsync(Routes.Sync);

    [RelayCommand]
    private Task OpenSupportAsync() => navigation.GoToAsync(Routes.Support);

    [RelayCommand]
    private Task ShowWhatsNewAsync() => whatsNew.ShowAsync();

    [RelayCommand]
    private Task OpenLicensesAsync() => navigation.GoToAsync(Routes.Licenses);

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            if (await backups.ExportAsync())
            {
                await TellAsync("Backup_SavedTitle", localization["Backup_SavedText"]);
            }
        }
        catch (Exception exception)
        {
            // Full storage, a cloud folder without a connection: the reason only comes from the system.
            await TellAsync("Backup_FailedTitle", exception.Message);
        }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        try
        {
            if (await backups.OpenAsync() is not { } backup)
            {
                return;
            }

            var confirmed = await dialogs.ConfirmAsync(
                localization["Backup_ReplaceTitle"],
                localization.Format("Backup_ReplaceText", backup.CreatedAt.LocalDateTime, backup.Workouts.Count, backup.Goals.Count, backup.Plans.Count),
                localization["Backup_Replace"],
                localization["Common_Cancel"]);
            if (!confirmed)
            {
                return;
            }

            await backups.RestoreAsync(backup);
            await TellAsync("Backup_RestoredTitle", localization["Backup_RestoredText"]);
            await navigation.GoToAsync(Routes.TodayRoot);
        }
        catch (BackupException exception)
        {
            await TellAsync("Backup_FailedTitle", localization[exception.Problem == BackupProblem.TooNew ? "Backup_TooNew" : "Backup_Unreadable"]);
        }
        catch (Exception exception)
        {
            await TellAsync("Backup_FailedTitle", exception.Message);
        }
    }

    private Task TellAsync(string title, string text) => dialogs.AlertAsync(localization[title], text, localization["Common_Close"]);

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (!isLoading && value is not null)
        {
            localization.SetLanguage(value.Code);
        }
    }

    partial void OnSelectedFigureChanged(FigureOption? value)
    {
        if (!isLoading && value is not null)
        {
            settings.Figure = value.Style;
        }
    }

    partial void OnOnlineAccessChanged(bool value) => settings.OnlineAccess = value;

    partial void OnHapticsChanged(bool value) => settings.Haptics = value;

    partial void OnVoiceCuesChanged(bool value) => settings.VoiceCues = value;

    partial void OnReadExercisesChanged(bool value) => settings.ReadExercises = value;

    partial void OnReadMistakesChanged(bool value) => settings.ReadMistakes = value;

    async partial void OnSharesWithUniTracksChanged(bool value)
    {
        if (!isLoading)
        {
            await uniTracks.SwitchAsync(value);
        }
    }
}
