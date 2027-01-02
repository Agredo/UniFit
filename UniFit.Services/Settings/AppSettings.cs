using System.Globalization;
using AgredoApplication.MVVM.Services.Abstractions.Storage;

namespace UniFit.Services.Settings;

public sealed class AppSettings(IPreferences preferences, TimeProvider time) : IAppSettings
{
    // Own container, because the interface asks for a name.
    private const string Container = "UniFit.Settings";

    private const string LanguageKey = "UniFit.Settings.Language";
    private const string OnlineAccessKey = "UniFit.Settings.OnlineAccess";
    private const string HapticsKey = "UniFit.Settings.Haptics";
    private const string VoiceCuesKey = "UniFit.Settings.VoiceCues";
    private const string ReadExercisesKey = "UniFit.Settings.ReadExercises";
    private const string ReadMistakesKey = "UniFit.Settings.ReadMistakes";
    private const string FigureKey = "UniFit.Settings.Figure";
    private const string GoldenFigureKey = "UniFit.Settings.GoldenFigure";
    private const string SharesWithUniTracksKey = "UniFit.Settings.SharesWithUniTracks";
    private const string ChangedAtKey = "UniFit.Settings.ChangedAt";

    public string Language
    {
        get => preferences.Get(LanguageKey, string.Empty, Container) ?? string.Empty;
        set => Change(Language, value, () => preferences.Set(LanguageKey, value, Container));
    }

    public bool OnlineAccess
    {
        get => preferences.Get(OnlineAccessKey, false, Container);
        set => preferences.Set(OnlineAccessKey, value, Container);
    }

    public bool Haptics
    {
        get => preferences.Get(HapticsKey, true, Container);
        set => Change(Haptics, value, () => preferences.Set(HapticsKey, value, Container));
    }

    public bool VoiceCues
    {
        get => preferences.Get(VoiceCuesKey, false, Container);
        set => Change(VoiceCues, value, () => preferences.Set(VoiceCuesKey, value, Container));
    }

    public bool ReadExercises
    {
        get => preferences.Get(ReadExercisesKey, false, Container);
        set => Change(ReadExercises, value, () => preferences.Set(ReadExercisesKey, value, Container));
    }

    public bool ReadMistakes
    {
        get => preferences.Get(ReadMistakesKey, true, Container);
        set => Change(ReadMistakes, value, () => preferences.Set(ReadMistakesKey, value, Container));
    }

    public FigureStyle Figure
    {
        get => (FigureStyle)preferences.Get(FigureKey, (int)FigureStyle.Male, Container);
        set => Change(Figure, value, () => preferences.Set(FigureKey, (int)value, Container));
    }

    public bool GoldenFigure
    {
        get => preferences.Get(GoldenFigureKey, true, Container);
        set => Change(GoldenFigure, value, () => preferences.Set(GoldenFigureKey, value, Container));
    }

    public bool SharesWithUniTracks
    {
        get => preferences.Get(SharesWithUniTracksKey, false, Container);
        set => preferences.Set(SharesWithUniTracksKey, value, Container);
    }

    public long ChangedAt
    {
        get => long.TryParse(preferences.Get(ChangedAtKey, string.Empty, Container), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0;
        set => preferences.Set(ChangedAtKey, value.ToString(CultureInfo.InvariantCulture), Container);
    }

    // The settings page also writes back what it has just read. That is no change.
    private void Change<T>(T previous, T value, Action save)
    {
        if (!EqualityComparer<T>.Default.Equals(previous, value))
        {
            save();
            ChangedAt = Math.Max(time.GetUtcNow().ToUnixTimeMilliseconds(), ChangedAt + 1);
        }
    }
}
