using CommunityToolkit.Maui.Storage;
using UniFit.Services.Backup;

namespace UniFit.Maui.Services.Backup;

/// <summary>The save and open dialogs of the system. They need no permission on any platform.</summary>
public sealed class BackupFiles : IBackupFiles
{
    // Android shows every file: some storage apps do not know what a .json is and would grey it out.
    private static readonly FilePickerFileType Types = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.Android] = ["*/*"],
        [DevicePlatform.iOS] = ["public.json"],
        [DevicePlatform.MacCatalyst] = ["public.json"],
        [DevicePlatform.WinUI] = [".json"],
    });

    public async Task<bool> SaveAsync(string fileName, byte[] content)
    {
        using var stream = new MemoryStream(content);
        var result = await FileSaver.Default.SaveAsync(fileName, stream);
        if (result.Exception is OperationCanceledException)
        {
            return false;
        }

        result.EnsureSuccess();
        return true;
    }

    public async Task<Stream?> OpenAsync() =>
        await FilePicker.Default.PickAsync(new PickOptions { FileTypes = Types }) is { } file ? await file.OpenReadAsync() : null;
}
