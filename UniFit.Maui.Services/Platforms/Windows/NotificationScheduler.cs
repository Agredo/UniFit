using System.Security;
using Microsoft.Win32;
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

    private ToastNotifier? notifier;

    public Task<bool> RequestPermissionAsync()
    {
        // Windows never asks. The user can only turn toasts off in the system settings.
        var setting = GetNotifier().Setting;
        return Task.FromResult(setting is not (NotificationSetting.DisabledForApplication or NotificationSetting.DisabledForUser or NotificationSetting.DisabledByGroupPolicy));
    }

    public Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications)
    {
        var target = GetNotifier();
        foreach (var planned in target.GetScheduledToastNotifications())
        {
            target.RemoveFromSchedule(planned);
        }

        foreach (var notification in notifications)
        {
            var content = new XmlDocument();
            content.LoadXml(
                $"""<toast><visual><binding template="ToastGeneric"><text>{SecurityElement.Escape(notification.Title)}</text><text>{SecurityElement.Escape(notification.Text)}</text></binding></visual></toast>""");
            target.AddToSchedule(new ScheduledToastNotification(content, new DateTimeOffset(notification.At)));
        }

        return Task.CompletedTask;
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

        return notifier = ToastNotificationManager.CreateToastNotifier(AppId);
    }
}
