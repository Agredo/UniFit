namespace UniFit.Data.Sync;

/// <summary>What gets synced. Everything that is stored belongs to one of these.</summary>
[Flags]
public enum SyncParts
{
    None = 0,
    Workouts = 1,
    Goals = 2,

    /// <summary>Own plans and the one that is running.</summary>
    Plans = 4,

    /// <summary>Profile and body weight.</summary>
    Profile = 8,
    Equipment = 16,
    Reminders = 32,
    Settings = 64,
    All = Workouts | Goals | Plans | Profile | Equipment | Reminders | Settings,
}
