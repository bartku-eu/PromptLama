using System.Text.RegularExpressions;
using Xunit;

namespace PromptLama.Tests;

public class AboutTests
{
    [Theory]
    [InlineData("RC Build 261230018", "RC", "261230018")]
    [InlineData("Beta Build 261230001", "Beta", "261230001")]
    [InlineData("1.0.0 Build 261230019", "1.0.0", "261230019")]
    public void ParsesPhaseOrVersionAndBuildSeparately(string informational, string expectedVersion, string expectedBuild)
    {
        var (version, build) = AboutInfo.ParseInformationalVersion(informational);
        Assert.Equal(expectedVersion, version);
        Assert.Equal(expectedBuild, build);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1.0.0")]
    public void MissingBuildMarkerUsesDashInsteadOfHardcodedValue(string? informational)
    {
        var (version, build) = AboutInfo.ParseInformationalVersion(informational);
        Assert.Equal("—", build);
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    [Fact]
    public void LocalizationProvidesPolishAndEnglishCatalogs()
    {
        var localizer = Localizer.Instance;
        Assert.Contains(localizer.Languages, language => language.Code == "pl" && language.DisplayName == "Polski");
        Assert.Contains(localizer.Languages, language => language.Code == "en" && language.DisplayName == "English");

        var plKeys = localizer.Keys("pl").OrderBy(key => key, StringComparer.Ordinal).ToArray();
        var enKeys = localizer.Keys("en").OrderBy(key => key, StringComparer.Ordinal).ToArray();
        Assert.Equal(plKeys, enKeys);
        Assert.True(plKeys.Length > 150);
    }

    [Fact]
    public void LocalizationSwitchesLanguageAtRuntime()
    {
        var localizer = Localizer.Instance;
        try
        {
            localizer.SetLanguage("pl");
            Assert.Equal("Ustawienia", Loc.T("Settings.Title"));
            var plVersion = Loc.T("About.Version");
            var plCreator = Loc.T("About.Creator");
            var plSoon = Loc.T("About.Soon");
            Assert.Equal("WERSJA", plVersion);
            Assert.Equal("TWÓRCA", plCreator);
            Assert.Equal("wkrótce", plSoon);
            Assert.Contains("Ollama Cloud", Loc.T("About.Description"));
            Assert.Contains("wysyłane do chmury Ollama", Loc.T("About.Description"));

            localizer.SetLanguage("en");
            Assert.Equal("Settings", Loc.T("Settings.Title"));
            Assert.Equal("VERSION", Loc.T("About.Version"));
            Assert.Equal("CREATOR", Loc.T("About.Creator"));
            Assert.Equal("Coming soon", Loc.T("About.Soon"));
            Assert.Contains("Ollama Cloud", Loc.T("About.Description"));
            Assert.Contains("sent to the Ollama cloud", Loc.T("About.Description"));
            Assert.Equal("pl", localizer.ResolveLanguage("de-DE"));
            Assert.Equal("en", localizer.ResolveLanguage("en-US"));
        }
        finally
        {
            localizer.SetLanguage("pl");
        }
    }

    [Fact]
    public void AboutTextsContainNoLegacyPlaceholdersOrFakeSocialUrls()
    {
        var localizer = Localizer.Instance;
        foreach (var key in new[]
                 {
                     "About.Tagline", "About.Description", "About.Creator", "About.Website",
                     "About.Facebook", "About.GitHub", "About.X", "About.Soon"
                 })
        {
            foreach (var language in new[] { "pl", "en" })
            {
                var value = localizer.GetForLanguage(language, key);
                Assert.DoesNotContain("bartku.pl", value);
                Assert.DoesNotContain("BARTKU Dev Studio", value);
                Assert.DoesNotContain("zostają na Twoim komputerze", value);
                Assert.DoesNotContain("facebook.com", value);
                Assert.DoesNotContain("twitter.com", value);
                Assert.DoesNotContain("x.com", value);
                Assert.DoesNotContain("instagram.com", value);
            }
        }
    }

    [Fact]
    public void SettingsPersistLanguageAndClonePreservesIt()
    {
        var settings = new AppSettings { Language = "en" };
        Assert.Equal("en", settings.Clone().Language);
        Assert.Equal("pl", new AppSettings().Language);
    }

    [Fact]
    public void AllXamlAndCodeLocalizationKeysExistInBothCatalogs()
    {
        var root = FindRepoRoot();
        var localizer = Localizer.Instance;
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var xaml = File.ReadAllText(Path.Combine(root, "src", "PromptLama", "MainWindow.axaml"));
        foreach (Match match in Regex.Matches(xaml, @"\{loc:Loc ([^}]+)\}"))
            keys.Add(match.Groups[1].Value);

        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src", "PromptLama"), "*.cs"))
        {
            var code = File.ReadAllText(file);
            foreach (Match match in Regex.Matches(code, @"Loc\.T\(""([^""]+)"""))
                keys.Add(match.Groups[1].Value);
            foreach (Match match in Regex.Matches(code, @"SetModelPickerEmptyText\(""([^""]+)"""))
                keys.Add(match.Groups[1].Value);
            foreach (Match match in Regex.Matches(code, @"""Capability\.[^""]+Description"""))
                keys.Add(match.Value.Trim('"'));
        }

        var plKeys = localizer.Keys("pl").ToHashSet(StringComparer.Ordinal);
        var enKeys = localizer.Keys("en").ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(keys);
        Assert.All(keys, key => Assert.True(plKeys.Contains(key), $"Brak klucza PL: {key}"));
        Assert.All(keys, key => Assert.True(enKeys.Contains(key), $"Brak klucza EN: {key}"));
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "PromptLama.sln"))) return directory.FullName;
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Nie znaleziono katalogu repozytorium PromptLama.");
    }
}
