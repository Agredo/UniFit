using System.Globalization;
using System.Resources;
using UniFit.Services.Settings;

namespace UniFit.Services.Localization;

/// <summary>Interface texts from <c>Strings.resx</c> (English) and <c>Strings.de.resx</c>.</summary>
public sealed class LocalizationService : ILocalizationService
{
    /// <summary>Key for texts the user wrote. They are the same in every language.</summary>
    public const string AnyLanguage = "any";

    private const string FallbackLanguage = "en";

    private static readonly ResourceManager Resources =
        new("UniFit.Services.Localization.Strings", typeof(LocalizationService).Assembly);

    private readonly IAppSettings settings;
    private readonly CultureInfo deviceCulture = CultureInfo.CurrentUICulture;

    public LocalizationService(IAppSettings settings)
    {
        this.settings = settings;
        Culture = Resolve(settings.Language);
        Apply();
    }

    public event EventHandler? LanguageChanged;

    public CultureInfo Culture { get; private set; }

    public IReadOnlyList<string> SupportedLanguages { get; } = ["de", FallbackLanguage];

    public string this[string key] => Resources.GetString(key, Culture) ?? key;

    public string Format(string key, params object[] arguments) => string.Format(Culture, this[key], arguments);

    public T? Pick<T>(IReadOnlyDictionary<string, T> texts) =>
        texts.TryGetValue(Culture.TwoLetterISOLanguageName, out var text) || texts.TryGetValue(AnyLanguage, out text) || texts.TryGetValue(FallbackLanguage, out text)
            ? text
            : default;

    public void SetLanguage(string language)
    {
        settings.Language = language;
        Culture = Resolve(language);
        Apply();
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private CultureInfo Resolve(string language)
    {
        if (!string.IsNullOrEmpty(language) && SupportedLanguages.Contains(language))
        {
            return CultureInfo.GetCultureInfo(language);
        }

        return SupportedLanguages.Contains(deviceCulture.TwoLetterISOLanguageName)
            ? deviceCulture
            : CultureInfo.GetCultureInfo(FallbackLanguage);
    }

    private void Apply()
    {
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
    }
}
