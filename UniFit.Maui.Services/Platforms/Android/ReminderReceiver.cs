using Android.App;
using Android.Content;
using AndroidX.Core.App;
using UniFit.Services.Reminders;

namespace UniFit.Maui.Services.Reminders;

/// <summary>
/// Shows a due reminder and sets the alarm for the next one. Android forgets alarms on a restart and
/// keeps them at the old instant when the clock or time zone changes, so those events arrive here too.
/// </summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged])]
public sealed class ReminderReceiver : BroadcastReceiver
{
    private const string ChannelId = "reminders";
    private const string ChannelName = "UniFit";
    private const string IconName = "exercises";
    private const int NotificationId = 1;
    private const int RequestCode = 1;

    /// <summary>After a restart an older reminder is no longer worth showing.</summary>
    private static readonly TimeSpan MaximumDelay = TimeSpan.FromHours(1);

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null)
        {
            return;
        }

        var now = DateTime.Now;
        var planned = ReminderStore.Load(context);
        var due = planned.LastOrDefault(notification => notification.At <= now);
        if (due is not null)
        {
            ReminderStore.Save(context, planned.Where(notification => notification.At > now));
            if (now - due.At <= MaximumDelay)
            {
                Show(context, due);
            }
        }

        ArmNext(context);
    }

    /// <summary>Android may deliver this a few minutes late. An exact alarm would need an extra permission.</summary>
    public static void ArmNext(Context context)
    {
        if (context.GetSystemService(Context.AlarmService) is not AlarmManager alarms)
        {
            return;
        }

        using var intent = new Intent(context, typeof(ReminderReceiver));
        var pending = PendingIntent.GetBroadcast(context, RequestCode, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
        alarms.Cancel(pending);

        var now = DateTime.Now;
        if (ReminderStore.Load(context).FirstOrDefault(notification => notification.At > now) is { } next)
        {
            alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, new DateTimeOffset(next.At).ToUnixTimeMilliseconds(), pending);
        }
    }

    private static void Show(Context context, ScheduledNotification notification)
    {
        var manager = NotificationManagerCompat.From(context)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            using var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Default);
            manager.CreateNotificationChannel(channel);
        }

        var icon = context.Resources?.GetIdentifier(IconName, "drawable", context.PackageName) ?? 0;
        var builder = new NotificationCompat.Builder(context, ChannelId);
        builder.SetSmallIcon(icon != 0 ? icon : global::Android.Resource.Drawable.IcDialogInfo);
        builder.SetContentTitle(notification.Title);
        builder.SetContentText(notification.Text);
        builder.SetAutoCancel(true);

        if (context.PackageManager?.GetLaunchIntentForPackage(context.PackageName!) is { } launch)
        {
            builder.SetContentIntent(PendingIntent.GetActivity(context, RequestCode, launch, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable));
        }

        manager.Notify(NotificationId, builder.Build()!);
    }
}
