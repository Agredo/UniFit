namespace UniFit.Services.UniTracks;

/// <summary>Workouts also earn points in UniTracks, if it is on the same device and the user wants that.</summary>
public interface IUniTracksLink
{
    bool IsOn { get; }

    /// <summary>There is something to switch: UniTracks is here, or the switch is still on.</summary>
    Task<bool> IsAvailableAsync();

    /// <summary>Off takes back what is there. UniTracks keeps what it has already counted.</summary>
    Task SwitchAsync(bool isOn);

    /// <summary>Call it when workouts have changed. Never throws: points elsewhere are no reason to disturb a workout.</summary>
    Task RefreshAsync();
}
