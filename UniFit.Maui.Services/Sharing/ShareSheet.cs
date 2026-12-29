using UniFit.Services.Sharing;

namespace UniFit.Maui.Services.Sharing;

public sealed class ShareSheet : IShareSheet
{
    public async Task ShareAsync(string title, string fileName, byte[] content)
    {
        var folder = Directory.CreateDirectory(Path.Combine(FileSystem.CacheDirectory, "share")).FullName;
        var path = Path.Combine(folder, fileName);
        await File.WriteAllBytesAsync(path, content);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = title,
            File = new ShareFile(path, "application/json"),
            PresentationSourceBounds = Center(),
        });
    }

    // The iPad and the Mac open the menu as a bubble that points at something.
    private static Rect Center() =>
        Application.Current?.Windows.FirstOrDefault()?.Page is { } page ? new Rect(page.Width / 2, page.Height / 2, 1, 1) : Rect.Zero;
}
