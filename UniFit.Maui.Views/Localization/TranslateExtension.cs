using System.ComponentModel;
using UniFit.Services.Localization;

namespace UniFit.Maui.Views.Localization;

/// <summary>One interface text that updates itself when the language changes.</summary>
public sealed class TranslatedText(ILocalizationService localization, string key) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Value => localization[key];

    internal void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
}

/// <summary>Hands out one <see cref="TranslatedText"/> per key. Set up once at app start.</summary>
public static class Translations
{
    private static readonly Dictionary<string, TranslatedText> Texts = [];
    private static ILocalizationService? service;

    public static void Initialize(ILocalizationService localization)
    {
        service = localization;
        localization.LanguageChanged += (_, _) =>
        {
            foreach (var text in Texts.Values)
            {
                text.Refresh();
            }
        };
    }

    public static TranslatedText Get(string key)
    {
        if (service is null)
        {
            throw new InvalidOperationException("Translations.Initialize has to run before the first page is created.");
        }

        if (!Texts.TryGetValue(key, out var text))
        {
            Texts[key] = text = new TranslatedText(service, key);
        }

        return text;
    }
}

/// <summary>Use as <c>Text="{loc:Translate Today_Goals}"</c>. Follows a language change at runtime.</summary>
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
        new Binding(nameof(TranslatedText.Value), BindingMode.OneWay, source: Translations.Get(Key));

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
