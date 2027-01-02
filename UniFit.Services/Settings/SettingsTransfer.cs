using UniFit.Data.Backup;
using UniFit.Services.Localization;

namespace UniFit.Services.Settings;

/// <summary>Reads and writes the settings as a whole, for backups and other devices.</summary>
public sealed class SettingsTransfer(IAppSettings settings, ILocalizationService localization)
{
    public BackupSettings Read() => new()
    {
        Language = settings.Language,
        Haptics = settings.Haptics,
        VoiceCues = settings.VoiceCues,
        ReadExercises = settings.ReadExercises,
        ReadMistakes = settings.ReadMistakes,
        Figure = settings.Figure.ToString(),
        GoldenFigure = settings.GoldenFigure,
    };

    /// <summary>Call it on the UI thread: another language changes all texts. What is missing or unknown stays as it is.</summary>
    public void Apply(BackupSettings saved)
    {
        settings.Haptics = saved.Haptics ?? settings.Haptics;
        settings.VoiceCues = saved.VoiceCues ?? settings.VoiceCues;
        settings.ReadExercises = saved.ReadExercises ?? settings.ReadExercises;
        settings.ReadMistakes = saved.ReadMistakes ?? settings.ReadMistakes;
        settings.GoldenFigure = saved.GoldenFigure ?? settings.GoldenFigure;
        if (Enum.TryParse<FigureStyle>(saved.Figure, out var figure) && Enum.IsDefined(figure))
        {
            settings.Figure = figure;
        }

        if (saved.Language is { } language && language != settings.Language && (language.Length == 0 || localization.SupportedLanguages.Contains(language)))
        {
            localization.SetLanguage(language);
        }
    }
}
