using UniFit.Models.Reminders;

namespace UniFit.Services.Reminders;

public interface IReminderService
{
    Task<IReadOnlyList<Reminder>> GetAllAsync();

    /// <summary>Adds a reminder for every day, or null when the user does not allow notifications.</summary>
    Task<Reminder?> AddAsync();

    /// <summary>Saves a change. Returns false when the user does not allow notifications.</summary>
    Task<bool> SaveAsync(Reminder reminder);

    Task DeleteAsync(Guid id);

    /// <summary>Plans the coming notifications again. Skips the rest of today when everything is done.</summary>
    Task RefreshAsync();
}
