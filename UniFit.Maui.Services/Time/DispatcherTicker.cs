using UniFit.Services.Time;

namespace UniFit.Maui.Services.Time;

public sealed class DispatcherTicker : ITicker
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(200);

    private IDispatcherTimer? timer;

    public event EventHandler? Tick;

    public void Start()
    {
        if (timer is null)
        {
            var dispatcher = Application.Current?.Dispatcher ?? throw new InvalidOperationException("No application dispatcher available.");
            timer = dispatcher.CreateTimer();
            timer.Interval = Interval;
            timer.Tick += (_, _) => Tick?.Invoke(this, EventArgs.Empty);
        }

        timer.Start();
    }

    public void Stop() => timer?.Stop();
}
