#if IOS || MACCATALYST
using Foundation;
using UniFit.Services.Reminders;
using UserNotifications;

namespace UniFit.Maui.Services.Reminders;

/// <summary>iOS and Mac: calendar triggers in local time, kept by the system.</summary>
public sealed class NotificationScheduler : INotificationScheduler
{
    public async Task<bool> RequestPermissionAsync()
    {
        var result = await UNUserNotificationCenter.Current.RequestAuthorizationAsync(UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound);
        return result.Item1;
    }

    public async Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications)
    {
        var center = UNUserNotificationCenter.Current;
        center.RemoveAllPendingNotificationRequests();

        foreach (var notification in notifications)
        {
            var content = new UNMutableNotificationContent
            {
                Title = notification.Title,
                Body = notification.Text,
                Sound = UNNotificationSound.Default,
            };
            var date = new NSDateComponents
            {
                Year = notification.At.Year,
                Month = notification.At.Month,
                Day = notification.At.Day,
                Hour = notification.At.Hour,
                Minute = notification.At.Minute,
            };
            var trigger = UNCalendarNotificationTrigger.CreateTrigger(date, repeats: false);
            await center.AddNotificationRequestAsync(UNNotificationRequest.FromIdentifier($"unifit-{notification.Id}", content, trigger));
        }
    }
}
#endif
