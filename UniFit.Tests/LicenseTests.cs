using System.Xml.Linq;
using UniFit.Data.Content;
using UniFit.Services.Licenses;
using Xunit;

namespace UniFit.Tests;

public sealed class LicenseTests
{
    // Only used to build or test the app, or without a licence because it is by the same author.
    private static readonly string[] NotListed = ["Stride.AssetCompiler", "xunit.v3", "AgredoApplication.MVVM.Services", "AgredoApplication.MVVM.Services.Maui"];

    private static readonly string[] Platforms = ["android", "ios", "maccatalyst", "windows"];

    // MAUI only brings its parts along.
    private static readonly Dictionary<string, string> Parts = new()
    {
        ["Microsoft.Maui.Controls"] = "Microsoft.Maui.Controls.Core",
    };

    private readonly ContentCatalog content = new();
    private readonly LicenseService licenses;

    public LicenseTests() => licenses = new LicenseService(content);

    /// <summary>A new package needs its licence on the page: see <c>tools/licenses</c>.</summary>
    [Fact]
    public void Every_package_the_projects_use_is_listed()
    {
        var assembly = typeof(LicenseTests).Assembly;
        var used = assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".csproj", StringComparison.Ordinal))
            .SelectMany(name =>
            {
                using var stream = assembly.GetManifestResourceStream(name)!;
                return XDocument.Load(stream).Descendants("PackageReference").Select(package => package.Attribute("Include")!.Value).ToList();
            })
            .Distinct()
            .Except(NotListed)
            .Select(name => Parts.GetValueOrDefault(name, name))
            .ToList();
        var listed = content.Licenses.Licenses.SelectMany(license => license.Packages).ToHashSet();

        Assert.True(used.Count > 10);
        Assert.Empty(used.Where(name => !listed.Contains(name)));
    }

    [Fact]
    public void Every_licence_has_its_text_and_an_address()
    {
        foreach (var license in content.Licenses.Licenses)
        {
            Assert.True(Uri.TryCreate(license.Url, UriKind.Absolute, out var url) && url.Scheme == "https", license.Name);
            Assert.All(license.Platforms, platform => Assert.Contains(platform, Platforms));
            var full = string.Join("\n\n", license.Texts.Select(key => content.Licenses.Texts[key]).Prepend(license.Copyright ?? string.Empty));
            var parts = licenses.TextOf(license);
            Assert.True(full.Length > 500, license.Name);
            Assert.Equal(Letters(full), Letters(string.Concat(parts)));
        }

        static string Letters(string text) => string.Concat(text.Where(letter => !char.IsWhiteSpace(letter)));
    }

    [Fact]
    public void Every_platform_only_lists_what_is_in_it()
    {
        Assert.All(Platforms, platform => Assert.Equal("UniFit", licenses.For(platform)[0].Name));
        Assert.Contains(licenses.For("ios"), license => license.Name == "MoltenVK");
        Assert.DoesNotContain(licenses.For("maccatalyst"), license => license.Name == "Stride");
        Assert.DoesNotContain(licenses.For("android"), license => license.Name == "Plugin.InAppBilling");
        Assert.Contains(licenses.For("windows"), license => license.Name == "Windows App SDK");
    }
}
