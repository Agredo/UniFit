using System.Globalization;
using Android.Content;
using UniFit.Services.Reminders;

namespace UniFit.Maui.Services.Reminders;

/// <summary>Planned notifications in the shared preferences, readable without starting the app's services.</summary>
internal static class ReminderStore
{
    private const string File = "unifit.reminders";
    private const string Key = "planned";
    private const char FieldSeparator = '\u001f';
    private const char EntrySeparator = '\u001e';

    public static void Save(Context context, IEnumerable<ScheduledNotification> notifications)
    {
        var text = string.Join(EntrySeparator, notifications.Select(n =>
            string.Join(FieldSeparator, n.Id.ToString(CultureInfo.InvariantCulture), n.At.ToString("s", CultureInfo.InvariantCulture), n.Title, n.Text)));

        using var preferences = context.GetSharedPreferences(File, FileCreationMode.Private);
        using var editor = preferences?.Edit();
        editor?.PutString(Key, text);
        editor?.Commit();
    }

    /// <summary>All entries, earliest first.</summary>
    public static IReadOnlyList<ScheduledNotification> Load(Context context)
    {
        using var preferences = context.GetSharedPreferences(File, FileCreationMode.Private);
        var text = preferences?.GetString(Key, null);
        return string.IsNullOrEmpty(text)
            ? []
            : text.Split(EntrySeparator)
                .Select(entry => entry.Split(FieldSeparator))
                .Where(fields => fields.Length == 4)
                .Select(fields => new ScheduledNotification(
                    int.Parse(fields[0], CultureInfo.InvariantCulture),
                    DateTime.ParseExact(fields[1], "s", CultureInfo.InvariantCulture),
                    fields[2],
                    fields[3]))
                .OrderBy(notification => notification.At)
                .ToList();
    }
}
