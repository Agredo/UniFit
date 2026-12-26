using Microsoft.UI.Windowing;
using Microsoft.Windows.AppLifecycle;

namespace UniFit.Maui.WinUI;

public partial class App : MauiWinUIApplication
{
    private const string InstanceKey = "UniFit";
    private static readonly TimeSpan RedirectTimeout = TimeSpan.FromSeconds(5);

    public App()
    {
        // The database belongs to one process, so a second start only shows the window that is already open.
        var first = AppInstance.FindOrRegisterForKey(InstanceKey);
        if (!first.IsCurrent)
        {
            var arguments = AppInstance.GetCurrent().GetActivatedEventArgs();
            Task.Run(() => first.RedirectActivationToAsync(arguments).AsTask()).Wait(RedirectTimeout);
            Environment.Exit(0);
        }

        first.Activated += (_, _) => ShowWindow();
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    private static void ShowWindow()
    {
        if (IPlatformApplication.Current?.Application.Windows.FirstOrDefault()?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window window)
        {
            return;
        }

        window.DispatcherQueue.TryEnqueue(() =>
        {
            if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            {
                presenter.Restore();
            }

            window.Activate();
        });
    }
}
