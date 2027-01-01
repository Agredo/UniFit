namespace UniFit.Services.Settings;

public enum FigureStyle
{
    Flat,
    Male,
    Female,
}

/// <summary>What the figure can look like in this build.</summary>
public interface IFigureSupport
{
    bool Has3D { get; }

    /// <summary>What the 3D figure needs and what this device has instead, or null if the build has no 3D at all.</summary>
    (string Needs, string Has)? Missing => null;
}

public static class FigureSupportExtensions
{
    /// <summary>Whether large views show the 3D figure: this device can, and the user has not chosen the flat one.</summary>
    public static bool Shows3D(this IFigureSupport figures, IAppSettings settings) => figures.Has3D && settings.Figure != FigureStyle.Flat;
}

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

    /// <summary>Common mistakes are part of what is read aloud. On by default.</summary>
    bool ReadMistakes { get; set; }

    /// <summary>The figure on the large views. Only has an effect where <see cref="IFigureSupport.Has3D"/> is true.</summary>
    FigureStyle Figure { get; set; }

    /// <summary>Only has an effect for supporters, see <c>ISupporterService</c>.</summary>
    bool GoldenFigure { get; set; }

    /// <summary>Workouts also count in UniTracks on this device. Off by default.</summary>
    bool SharesWithUniTracks { get; set; }

    /// <summary>
    /// When the user last changed something, Unix time in milliseconds, or 0. <see cref="OnlineAccess"/> and
    /// <see cref="SharesWithUniTracks"/> do not count, they never leave the device.
    /// </summary>
    long ChangedAt { get; set; }
}
