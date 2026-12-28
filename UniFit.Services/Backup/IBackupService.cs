using UniFit.Data.Backup;

namespace UniFit.Services.Backup;

public enum BackupProblem
{
    /// <summary>Another file, or a damaged one.</summary>
    Unreadable,

    /// <summary>Written by a newer version of the app.</summary>
    TooNew,
}

public sealed class BackupException(BackupProblem problem, Exception? inner = null) : Exception(problem.ToString(), inner)
{
    public BackupProblem Problem { get; } = problem;
}

/// <summary>Saves everything the user entered to a file and brings it back.</summary>
public interface IBackupService
{
    /// <returns>False when the user cancelled.</returns>
    Task<bool> ExportAsync();

    /// <summary>Lets the user choose a file and checks it. Changes nothing yet.</summary>
    /// <returns>Null when the user cancelled.</returns>
    /// <exception cref="BackupException">The file cannot be used.</exception>
    Task<BackupContent?> OpenAsync();

    /// <summary>Replaces everything on this device. Either all of it arrives or nothing changes.</summary>
    Task RestoreAsync(BackupContent backup);
}

/// <summary>The file dialogs of the platform.</summary>
public interface IBackupFiles
{
    /// <returns>False when the user cancelled.</returns>
    Task<bool> SaveAsync(string fileName, byte[] content);

    /// <returns>Null when the user cancelled.</returns>
    Task<Stream?> OpenAsync();
}
