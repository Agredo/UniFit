using Android.App;
using Android.Content;
using AndroidX.Core.App;
using UniFit.Services.Reminders;

namespace UniFit.Maui.Services.Reminders;

/// <summary>Android: the plan is stored, and only the next notification has an alarm.</summary>
public sealed class NotificationScheduler : INotificationScheduler
{
    private static Context Context => global::Android.App.Application.Context;

    public async Task<bool> RequestPermissionAsync()
    {
        var status = await Permissions.RequestAsync<Permissions.PostNotifications>();
        return status == PermissionStatus.Granted && NotificationManagerCompat.From(Context)!.AreNotificationsEnabled();
    }

    public Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications)
    {
        ReminderStore.Save(Context, notifications);
        ReminderReceiver.ArmNext(Context);
        return Task.CompletedTask;
    }
}
