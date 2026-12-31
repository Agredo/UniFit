using System.Text;
using UniFit.Data.Content;
using UniFit.Models.Licenses;

namespace UniFit.Services.Licenses;

public interface ILicenseService
{
    /// <summary>What is in the app on the given platform, in the order of the list: UniFit itself first.</summary>
    IReadOnlyList<SoftwareLicense> For(string platform);

    SoftwareLicense Find(string name);

    /// <summary>The full text in parts of a few paragraphs. Some are as long as a book, too long for a single label.</summary>
    IReadOnlyList<string> TextOf(SoftwareLicense license);
}

public sealed class LicenseService(IContentCatalog content) : ILicenseService
{
    private const int PartLength = 1200;

    /// <summary>The name of this platform in the list.</summary>
    public static string ThisPlatform { get; } =
        OperatingSystem.IsAndroid() ? "android"
        : OperatingSystem.IsMacCatalyst() ? "maccatalyst" // Also counts as iOS, so it has to come first.
        : OperatingSystem.IsIOS() ? "ios"
        : "windows";

    public IReadOnlyList<SoftwareLicense> For(string platform) =>
        [.. content.Licenses.Licenses.Where(license => license.Platforms.Count == 0 || license.Platforms.Contains(platform))];

    public SoftwareLicense Find(string name) => content.Licenses.Licenses.First(license => license.Name == name);

    public IReadOnlyList<string> TextOf(SoftwareLicense license)
    {
        var parts = new List<string>();
        var part = new StringBuilder();
        foreach (var paragraph in license.Texts.SelectMany(key => content.Licenses.Texts[key].Split("\n\n")).Prepend(license.Copyright).OfType<string>())
        {
            if (part.Length > 0 && part.Length + paragraph.Length > PartLength)
            {
                parts.Add(part.ToString());
                part.Clear();
            }

            part.Append(part.Length > 0 ? "\n\n" : string.Empty).Append(paragraph.Trim('\n'));
        }

        parts.Add(part.ToString());
        return parts;
    }
}
