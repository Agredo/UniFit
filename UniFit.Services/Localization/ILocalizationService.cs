using System.Globalization;

namespace UniFit.Services.Localization;

public interface ILocalizationService
{
    /// <summary>Raised after the language changed; bound texts refresh themselves.</summary>
    event EventHandler? LanguageChanged;

    CultureInfo Culture { get; }

    /// <summary>Two-letter codes the app ships texts for.</summary>
    IReadOnlyList<string> SupportedLanguages { get; }

    string this[string key] { get; }

    string Format(string key, params object[] arguments);

    /// <summary>Picks the entry for the current language, falling back to English.</summary>
    T? Pick<T>(IReadOnlyDictionary<string, T> texts);

    /// <param name="language">Two-letter code, or empty to follow the device.</param>
    void SetLanguage(string language);
}
