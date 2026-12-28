using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Settings;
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
    private bool isLoading;

    public SettingsPageViewModel(IAppSettings settings, ILocalizationService localization, IWelcomeService welcome, INavigationService navigation, IFigureSupport figureSupport)
    {
        this.settings = settings;
        this.localization = localization;
        this.welcome = welcome;
        this.navigation = navigation;
        this.figureSupport = figureSupport;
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

    public override Task AppearingAsync()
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
        OnlineAccess = settings.OnlineAccess;
        Haptics = settings.Haptics;
        VoiceCues = settings.VoiceCues;
        ReadExercises = settings.ReadExercises;
        isLoading = false;
        return Task.CompletedTask;
    }

    /// <summary>The tour that follows is about the start page.</summary>
    [RelayCommand]
    private async Task ShowWelcomeAsync()
    {
        await welcome.ShowAgainAsync();
        await navigation.GoToAsync(Routes.TodayRoot);
    }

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
}
