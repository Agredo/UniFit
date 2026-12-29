using UniFit.Data.Sharing;

namespace UniFit.Services.Sharing;

public enum ShareProblem
{
    /// <summary>Another file, or a damaged one.</summary>
    Unreadable,

    /// <summary>Made by a newer version of the app.</summary>
    TooNew,

    /// <summary>A backup of everything. That gets restored in the settings.</summary>
    IsBackup,
}

public sealed class ShareException(ShareProblem problem, Exception? inner = null) : Exception(problem.ToString(), inner)
{
    public ShareProblem Problem { get; } = problem;
}

/// <summary>What was new on this device.</summary>
public sealed record ImportResult(int Plans, int Equipment)
{
    public bool IsEmpty => Plans + Equipment == 0;
}

/// <summary>Gives single plans or the equipment to somebody else, and takes them.</summary>
public interface ISharingService
{
    /// <summary>What waits for a device to be chosen on the sync page.</summary>
    SharedContent? Outgoing { get; set; }

    /// <returns>Null if it is not an own plan. Everybody has the built-in ones.</returns>
    Task<SharedContent?> FromPlanAsync(string planId);

    /// <returns>Null without equipment.</returns>
    Task<SharedContent?> FromEquipmentAsync();

    /// <summary>One line that says what it is.</summary>
    string Describe(SharedContent content);

    /// <summary>Opens the share menu of the system.</summary>
    Task ShareFileAsync(SharedContent content);

    /// <returns>False when the user cancelled.</returns>
    Task<bool> SaveFileAsync(SharedContent content);

    /// <summary>Lets the user choose a file and checks it. Adds nothing yet.</summary>
    /// <returns>Null when the user cancelled.</returns>
    /// <exception cref="ShareException">The file cannot be used.</exception>
    Task<SharedContent?> OpenFileAsync();

    /// <exception cref="ShareException">The content cannot be used.</exception>
    void Check(SharedContent content);

    /// <summary>Adds what is not here yet. Nothing gets replaced.</summary>
    Task<ImportResult> ImportAsync(SharedContent content);
}

/// <summary>The share menu of the platform.</summary>
public interface IShareSheet
{
    Task ShareAsync(string title, string fileName, byte[] content);
}
