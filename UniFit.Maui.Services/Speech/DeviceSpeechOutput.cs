using UniFit.Services.Feedback;
using UniFit.Services.Localization;
#if IOS || MACCATALYST
using AVFoundation;
#endif

namespace UniFit.Maui.Services.Speech;

/// <summary>
/// Uses the voice of the operating system. It calls MAUI directly, because the interface of the
/// Agredo package cannot stop a text that is being spoken.
/// </summary>
public sealed class DeviceSpeechOutput(ILocalizationService localization) : ISpeechOutput
{
#if IOS || MACCATALYST
    private static bool playbackCategorySet;
#endif

    public async Task SpeakAsync(string text, CancellationToken cancellation = default)
    {
        var language = localization.Culture.TwoLetterISOLanguageName;
        var voices = await TextToSpeech.Default.GetLocalesAsync();
        var voice = voices.FirstOrDefault(v => v.Language?.StartsWith(language, StringComparison.OrdinalIgnoreCase) == true);
        cancellation.ThrowIfCancellationRequested();
#if IOS || MACCATALYST
        PrepareAudioSession();
#endif
        await TextToSpeech.Default.SpeakAsync(text, new SpeechOptions { Locale = voice, Volume = 1f }, cancellation);
    }

#if IOS || MACCATALYST
    /// <summary>
    /// The default category (SoloAmbient) is silent while the ring or side switch is muted. Speech
    /// needs the Playback category to stay audible; DuckOthers lowers music instead of stopping it.
    /// </summary>
    private static void PrepareAudioSession()
    {
        var session = AVAudioSession.SharedInstance();
        if (!playbackCategorySet)
        {
            session.SetCategory(AVAudioSessionCategory.Playback, AVAudioSessionCategoryOptions.DuckOthers);
            playbackCategorySet = true;
        }

        session.SetActive(true);
    }
#endif
}
