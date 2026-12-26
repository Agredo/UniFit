namespace UniFit.Services.Reminders;

/// <param name="At">Local time.</param>
public sealed record ScheduledNotification(int Id, DateTime At, string Title, string Text);

/// <summary>Hands notifications to the operating system. Implemented once per platform.</summary>
public interface INotificationScheduler
{
    /// <summary>Asks the user if necessary. False when notifications are turned off for the app.</summary>
    Task<bool> RequestPermissionAsync();

    /// <summary>Drops everything that was planned before and plans the given notifications.</summary>
    Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications);
}
