using AgredoApplication.MVVM.Services.Abstractions.Storage;

namespace UniFit.Services.Settings;

public sealed class AppSettings(IPreferences preferences) : IAppSettings
{
    // Own container, because the interface asks for a name.
    private const string Container = "UniFit.Settings";

    private const string LanguageKey = "UniFit.Settings.Language";
    private const string OnlineAccessKey = "UniFit.Settings.OnlineAccess";
    private const string HapticsKey = "UniFit.Settings.Haptics";
    private const string VoiceCuesKey = "UniFit.Settings.VoiceCues";
    private const string ReadExercisesKey = "UniFit.Settings.ReadExercises";
    private const string FigureKey = "UniFit.Settings.Figure";

    public string Language
    {
        get => preferences.Get(LanguageKey, string.Empty, Container) ?? string.Empty;
        set => preferences.Set(LanguageKey, value, Container);
    }

    public bool OnlineAccess
    {
        get => preferences.Get(OnlineAccessKey, false, Container);
        set => preferences.Set(OnlineAccessKey, value, Container);
    }

    public bool Haptics
    {
        get => preferences.Get(HapticsKey, true, Container);
        set => preferences.Set(HapticsKey, value, Container);
    }

    public bool VoiceCues
    {
        get => preferences.Get(VoiceCuesKey, false, Container);
        set => preferences.Set(VoiceCuesKey, value, Container);
    }

    public bool ReadExercises
    {
        get => preferences.Get(ReadExercisesKey, false, Container);
        set => preferences.Set(ReadExercisesKey, value, Container);
    }

    public FigureStyle Figure
    {
        get => (FigureStyle)preferences.Get(FigureKey, (int)FigureStyle.Male, Container);
        set => preferences.Set(FigureKey, (int)value, Container);
    }
}
