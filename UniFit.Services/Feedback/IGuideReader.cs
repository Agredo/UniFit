namespace UniFit.Services.Feedback;

/// <summary>Reads the sections of an exercise aloud, one after the other. Every page has its own reader.</summary>
public interface IGuideReader
{
    event EventHandler? Changed;

    bool IsReading { get; }

    /// <summary>Index of the section that is being read, or -1.</summary>
    int Section { get; }

    /// <summary>True when the device could not speak.</summary>
    bool HasFailed { get; }

    /// <summary>True when exercises are read as soon as they are opened.</summary>
    bool IsAutomatic { get; set; }

    /// <summary>Shows the reader a new text. It starts by itself if that is wanted, but only once per text.</summary>
    void Open(string id, IReadOnlyList<IReadOnlyList<string>> sections);

    void Read(int from = 0);

    void Stop();
}
