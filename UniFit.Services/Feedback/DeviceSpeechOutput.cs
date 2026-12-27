using AgredoApplication.MVVM.Services.Abstractions.Media;
using AgredoApplication.MVVM.Services.Models.Media;
using UniFit.Services.Localization;

namespace UniFit.Services.Feedback;

/// <summary>Uses the voice of the operating system.</summary>
public sealed class DeviceSpeechOutput(ITextToSpeech speech, ILocalizationService localization) : ISpeechOutput
{
    public async Task SpeakAsync(string text, CancellationToken cancellation = default)
    {
        var language = localization.Culture.TwoLetterISOLanguageName;
        var voices = await speech.GetLocalesAsync();
        var voice = voices.FirstOrDefault(v => v.Language?.StartsWith(language, StringComparison.OrdinalIgnoreCase) == true);
        cancellation.ThrowIfCancellationRequested();
        await speech.SpeakAsync(text, new SpeechOptions { Locale = voice }, cancellation);
    }
}
