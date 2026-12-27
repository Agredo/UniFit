using CommunityToolkit.Mvvm.ComponentModel;
using UniFit.Services.Localization;
using UniFit.Services.Settings;

namespace UniFit.ViewModels.Pages;

public sealed record LanguageOption(string Code, string Name);

public partial class SettingsPageViewModel : PageViewModel
{
    private readonly IAppSettings settings;
    private readonly ILocalizationService localization;
    private bool isLoading;

    public SettingsPageViewModel(IAppSettings settings, ILocalizationService localization)
    {
        this.settings = settings;
        this.localization = localization;
    }

    [ObservableProperty]
    private IReadOnlyList<LanguageOption> languages = [];

    [ObservableProperty]
    private LanguageOption? selectedLanguage;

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
        OnlineAccess = settings.OnlineAccess;
        Haptics = settings.Haptics;
        VoiceCues = settings.VoiceCues;
        ReadExercises = settings.ReadExercises;
        isLoading = false;
        return Task.CompletedTask;
    }

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (!isLoading && value is not null)
        {
            localization.SetLanguage(value.Code);
        }
    }

    partial void OnOnlineAccessChanged(bool value) => settings.OnlineAccess = value;

    partial void OnHapticsChanged(bool value) => settings.Haptics = value;

    partial void OnVoiceCuesChanged(bool value) => settings.VoiceCues = value;

    partial void OnReadExercisesChanged(bool value) => settings.ReadExercises = value;
}
