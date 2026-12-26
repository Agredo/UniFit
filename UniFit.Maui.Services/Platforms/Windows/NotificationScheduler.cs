using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Microsoft.Windows.AppLifecycle;
using UniFit.Services.Reminders;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace UniFit.Maui.Services.Reminders;

/// <summary>
/// Windows: scheduled toasts. They appear while the app is closed. An unpackaged app has no identity,
/// so it registers one for the current user first.
/// </summary>
public sealed class NotificationScheduler : INotificationScheduler
{
    private const string AppId = "AgredoApplication.UniFit";
    private const string AppName = "UniFit";
    private const string LinkScheme = "unifit";
    private static readonly TimeSpan IntroductionTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan IntroductionStep = TimeSpan.FromMilliseconds(50);

    private ToastNotifier? notifier;

    public async Task<bool> RequestPermissionAsync()
    {
        // Windows never asks. The user can only turn toasts off in the system settings.
        var target = GetNotifier();
        await IntroduceAsync(target);
        return ReadSetting(target) is not (NotificationSetting.DisabledForApplication or NotificationSetting.DisabledForUser or NotificationSetting.DisabledByGroupPolicy);
    }

    public async Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications)
    {
        var target = GetNotifier();
        foreach (var planned in target.GetScheduledToastNotifications())
        {
            target.RemoveFromSchedule(planned);
        }

        if (notifications.Count == 0)
        {
            return;
        }

        await IntroduceAsync(target);
        foreach (var notification in notifications)
        {
            target.AddToSchedule(new ScheduledToastNotification(CreateContent(notification.Title, notification.Text), new DateTimeOffset(notification.At)));
        }
    }

    /// <summary>
    /// Windows only gets to know an unpackaged app when it shows a toast. Planned toasts of an unknown
    /// app are dropped without an error, so a silent one goes first and is removed right away.
    /// </summary>
    private static async Task IntroduceAsync(ToastNotifier target)
    {
        if (ReadSetting(target) is not null)
        {
            return;
        }

        target.Show(new ToastNotification(CreateContent(AppName, string.Empty)) { SuppressPopup = true });
        for (var waited = TimeSpan.Zero; waited < IntroductionTimeout && ReadSetting(target) is null; waited += IntroductionStep)
        {
            await Task.Delay(IntroductionStep);
        }

        ToastNotificationManager.History.Clear(AppId);
    }

    /// <returns>Null while Windows does not know the app.</returns>
    private static NotificationSetting? ReadSetting(ToastNotifier target)
    {
        try
        {
            return target.Setting;
        }
        catch (COMException)
        {
            return null;
        }
    }

    private static XmlDocument CreateContent(string title, string text)
    {
        var content = new XmlDocument();
        content.LoadXml(
            $"""<toast activationType="protocol" launch="{LinkScheme}:"><visual><binding template="ToastGeneric"><text>{SecurityElement.Escape(title)}</text><text>{SecurityElement.Escape(text)}</text></binding></visual></toast>""");
        return content;
    }

    private ToastNotifier GetNotifier()
    {
        if (notifier is not null)
        {
            return notifier;
        }

        if (AppInfo.Current.PackagingModel == AppPackagingModel.Packaged)
        {
            return notifier = ToastNotificationManager.CreateToastNotifier();
        }

        using (var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppId}"))
        {
            key.SetValue("DisplayName", AppName);
        }

        // A click on the toast opens this link and with it the app.
        ActivationRegistrationManager.RegisterForProtocolActivation(LinkScheme, string.Empty, AppName, string.Empty);

        return notifier = ToastNotificationManager.CreateToastNotifier(AppId);
    }
}
