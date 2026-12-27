using UniFit.Services.Feedback;
using UniFit.Services.Localization;

namespace UniFit.Maui.Services.Speech;

/// <summary>
/// Uses the voice of the operating system. It calls MAUI directly, because the interface of the
/// Agredo package cannot stop a text that is being spoken.
/// </summary>
public sealed class DeviceSpeechOutput(ILocalizationService localization) : ISpeechOutput
{
    public async Task SpeakAsync(string text, CancellationToken cancellation = default)
    {
        var language = localization.Culture.TwoLetterISOLanguageName;
        var voices = await TextToSpeech.Default.GetLocalesAsync();
        var voice = voices.FirstOrDefault(v => v.Language?.StartsWith(language, StringComparison.OrdinalIgnoreCase) == true);
        cancellation.ThrowIfCancellationRequested();
        await TextToSpeech.Default.SpeakAsync(text, new SpeechOptions { Locale = voice }, cancellation);
    }
}
