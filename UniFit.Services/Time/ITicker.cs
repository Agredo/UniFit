namespace UniFit.Services.Time;

/// <summary>Regular tick on the UI thread while a workout runs.</summary>
public interface ITicker
{
    event EventHandler? Tick;
    void Start();
    void Stop();
}
