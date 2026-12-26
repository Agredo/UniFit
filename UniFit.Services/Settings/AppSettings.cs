using AgredoApplication.MVVM.Services.Abstractions.Storage;

namespace UniFit.Services.Settings;

public sealed class AppSettings(IPreferences preferences) : IAppSettings
{
    private const string LanguageKey = "UniFit.Settings.Language";
    private const string OnlineAccessKey = "UniFit.Settings.OnlineAccess";
    private const string HapticsKey = "UniFit.Settings.Haptics";
    private const string VoiceCuesKey = "UniFit.Settings.VoiceCues";

    public string Language
    {
        get => preferences.Get(LanguageKey, string.Empty, null) ?? string.Empty;
        set => preferences.Set(LanguageKey, value, null);
    }

    public bool OnlineAccess
    {
        get => preferences.Get(OnlineAccessKey, false, null);
        set => preferences.Set(OnlineAccessKey, value, null);
    }

    public bool Haptics
    {
        get => preferences.Get(HapticsKey, true, null);
        set => preferences.Set(HapticsKey, value, null);
    }

    public bool VoiceCues
    {
        get => preferences.Get(VoiceCuesKey, false, null);
        set => preferences.Set(VoiceCuesKey, value, null);
    }
}
