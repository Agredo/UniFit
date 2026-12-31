using System.Globalization;
using System.Xml.Linq;
using AgredoApplication.WhatsNew;
using UniFit.Services.Guidance;
using Xunit;

namespace UniFit.Tests;

public sealed class WhatsNewTests : IDisposable
{
    private readonly CultureInfo culture = CultureInfo.CurrentUICulture;
    private readonly ReleaseNotes notes = ReleaseNotes.FromResource(typeof(WelcomeService).Assembly, "whats-new.json");

    public void Dispose() => CultureInfo.CurrentUICulture = culture;

    /// <summary>Whoever raises the version also writes down what is new in it.</summary>
    [Fact]
    public void The_version_of_the_app_has_notes()
    {
        using var project = typeof(WhatsNewTests).Assembly.GetManifestResourceStream("UniFit.Maui.csproj")!;
        var version = XDocument.Load(project).Descendants("ApplicationDisplayVersion").Single().Value;

        Assert.Equal(version, notes.Releases[0].Version);
        Assert.NotEmpty(notes.Releases[0].Changes);
    }

    [Fact]
    public void Everything_is_written_in_both_languages()
    {
        foreach (var text in notes.Releases.SelectMany(release => release.Changes.SelectMany(change => new[] { change.Title, change.Text }).Append(release.Title)))
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            var english = text.Value;
            CultureInfo.CurrentUICulture = new CultureInfo("de");
            Assert.False(string.IsNullOrWhiteSpace(english));
            Assert.NotEqual(english, text.Value);
        }
    }
}
