namespace UniFit.Services.Settings;

public interface IAppSettings
{
    /// <summary>Two-letter code, or empty to follow the device.</summary>
    string Language { get; set; }

    /// <summary>
    /// Master switch for everything that needs the internet. Every online feature has to check it
    /// before it sends a request. Off by default.
    /// </summary>
    bool OnlineAccess { get; set; }

    bool Haptics { get; set; }
    bool VoiceCues { get; set; }

    /// <summary>Reads an exercise aloud as soon as it is opened.</summary>
    bool ReadExercises { get; set; }
}
