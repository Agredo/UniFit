namespace UniFit.Services.Feedback;

/// <summary>
/// Speaks a text in the language of the app. The only place that knows a voice, so the voice of the
/// device can be exchanged for another one, for example an ONNX model.
/// </summary>
public interface ISpeechOutput
{
    /// <summary>Returns when the text was spoken. Throws when the device cannot speak.</summary>
    Task SpeakAsync(string text, CancellationToken cancellation = default);
}
