using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace PromptLama.Tests;

public class ProjectPolicyTests
{
    private static readonly string[] StateFields = ["date", "sequence", "buildId", "versionCode", "phase", "versionName", "lastResult"];

    private static string RepoRoot
    {
        get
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

    private static string ReadStateFields(string path, out JsonElement root)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        root = document.RootElement.Clone();
        Assert.Equal(JsonValueKind.Object, root.ValueKind);
        var names = root.EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToArray();
        Assert.Equal(StateFields.OrderBy(name => name).ToArray(), names);
        return root.GetProperty("phase").GetString() ?? string.Empty;
    }

    [Fact]
    public void CurrentBuildState_UsesStandardSchema()
    {
        var statePath = Path.Combine(RepoRoot, "build-state.json");
        using var document = JsonDocument.Parse(File.ReadAllText(statePath));
        var root = document.RootElement;
        Assert.Equal(StateFields.OrderBy(name => name).ToArray(), root.EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToArray());

        var date = root.GetProperty("date").GetString()!;
        Assert.True(DateOnly.TryParseExact(date, "yyyy-MM-dd", out _), $"Nieprawidłowa data: {date}");
        var sequence = root.GetProperty("sequence").GetInt32();
        Assert.InRange(sequence, 1, 999);
        var buildId = root.GetProperty("buildId").GetString()!;
        var expectedPrefix = date[2..4] + date[5..7] + date[8..10];
        Assert.Equal($"{expectedPrefix}{sequence:000}", buildId);
        Assert.True(root.GetProperty("versionCode").GetInt32() > 0);
        var phase = root.GetProperty("phase").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(phase));
        Assert.Equal($"{phase}-{buildId}", root.GetProperty("versionName").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("lastResult").GetString()));
    }

    [Fact]
    public void AllocateBuildId_MigratesLegacyState_PreservingNumbering()
    {
        var directory = Directory.CreateTempSubdirectory("promptlama-state-").FullName;
        try
        {
            var today = DateTime.Today;
            var compact = today.ToString("yyMMdd");
            var legacy = new Dictionary<string, object>
            {
                ["phase"] = "Beta",
                ["lastDate"] = compact,
                ["lastSequence"] = 1,
                ["lastBuildId"] = $"{compact}001"
            };
            var statePath = Path.Combine(directory, "build-state.json");
            File.WriteAllText(statePath, JsonSerializer.Serialize(legacy));

            var run = RunAllocator(directory, "Beta");
            Assert.Equal(0, run.ExitCode);
            var expectedBuildId = $"{compact}002";
            Assert.Equal(expectedBuildId, run.Stdout.Trim());

            using var document = JsonDocument.Parse(File.ReadAllText(statePath));
            var root = document.RootElement;
            Assert.Equal(StateFields.OrderBy(name => name).ToArray(), root.EnumerateObject().Select(property => property.Name).OrderBy(name => name).ToArray());
            Assert.Equal(today.ToString("yyyy-MM-dd"), root.GetProperty("date").GetString());
            Assert.Equal(2, root.GetProperty("sequence").GetInt32());
            Assert.Equal(expectedBuildId, root.GetProperty("buildId").GetString());
            Assert.Equal(1, root.GetProperty("versionCode").GetInt32());
            Assert.Equal("Beta", root.GetProperty("phase").GetString());
            Assert.Equal($"Beta-{expectedBuildId}", root.GetProperty("versionName").GetString());
            Assert.Equal("allocated", root.GetProperty("lastResult").GetString());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void AllocateBuildId_FromStandardState_IncrementsSequenceAndVersionCode()
    {
        var directory = Directory.CreateTempSubdirectory("promptlama-state-").FullName;
        try
        {
            var today = DateTime.Today;
            var compact = today.ToString("yyMMdd");
            var statePath = Path.Combine(directory, "build-state.json");
            var state = new Dictionary<string, object>
            {
                ["date"] = today.ToString("yyyy-MM-dd"),
                ["sequence"] = 4,
                ["buildId"] = $"{compact}004",
                ["versionCode"] = 10,
                ["phase"] = "RC",
                ["versionName"] = $"RC-{compact}004",
                ["lastResult"] = "allocated"
            };
            File.WriteAllText(statePath, JsonSerializer.Serialize(state));

            var run = RunAllocator(directory, "RC");
            Assert.Equal(0, run.ExitCode);
            var expectedBuildId = $"{compact}005";
            Assert.Equal(expectedBuildId, run.Stdout.Trim());

            using var document = JsonDocument.Parse(File.ReadAllText(statePath));
            var root = document.RootElement;
            Assert.Equal(5, root.GetProperty("sequence").GetInt32());
            Assert.Equal(11, root.GetProperty("versionCode").GetInt32());
            Assert.Equal(expectedBuildId, root.GetProperty("buildId").GetString());
            Assert.Equal($"RC-{expectedBuildId}", root.GetProperty("versionName").GetString());
            Assert.Equal("allocated", root.GetProperty("lastResult").GetString());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void ThemeContract_UsesTenDipCardsAndSixteenDipPaddingInBothThemes()
    {
        var appPath = Path.Combine(RepoRoot, "src", "PromptLama", "App.axaml");
        var document = XDocument.Load(appPath);
        XNamespace av = "https://github.com/avaloniaui";
        var styles = document.Descendants(av + "Style").ToList();

        Assert.DoesNotContain(styles, style => (string?)style.Attribute("Selector") == "Window.modern Border.card");
        var card = styles.Single(style => (string?)style.Attribute("Selector") == "Border.card");
        var setters = card.Elements(av + "Setter").ToDictionary(
            setter => (string?)setter.Attribute("Property") ?? string.Empty,
            setter => (string?)setter.Attribute("Value"));
        Assert.Equal("10", setters["CornerRadius"]);
        Assert.Equal("16", setters["Padding"]);
    }

    [Fact]
    public void WindowContract_UsesThirtySixDipTitleBarAndNoLegacyCardPadding()
    {
        var windowPath = Path.Combine(RepoRoot, "src", "PromptLama", "MainWindow.axaml");
        var document = XDocument.Load(windowPath);
        XNamespace av = "https://github.com/avaloniaui";
        var window = document.Root!;

        Assert.Equal("36", (string?)window.Attribute("ExtendClientAreaTitleBarHeightHint"));
        Assert.Contains(window.Descendants(av + "Grid"), grid => (string?)grid.Attribute("RowDefinitions") == "36,*");
        var text = File.ReadAllText(windowPath);
        Assert.DoesNotContain("Padding=\"22\"", text);

        var captionGroup = window.Descendants(av + "StackPanel").FirstOrDefault(stack =>
            (string?)stack.Attribute("Grid.Column") == "1" &&
            (string?)stack.Attribute("Margin") == "0,0,4,0" &&
            stack.Elements(av + "Button").Any(button => ((string?)button.Attribute("Classes") ?? string.Empty).Contains("caption")));
        Assert.NotNull(captionGroup);
    }

    private static (int ExitCode, string Stdout, string Stderr) RunAllocator(string root, string phase)
    {
        var script = Path.Combine(RepoRoot, "tools", "allocate_build_id.py");
        foreach (var executable in new[] { "python3", "python" })
        {
            try
            {
                var start = new ProcessStartInfo(executable)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    WorkingDirectory = RepoRoot
                };
                start.ArgumentList.Add(script);
                start.ArgumentList.Add("--root");
                start.ArgumentList.Add(root);
                start.ArgumentList.Add("--phase");
                start.ArgumentList.Add(phase);
                using var process = Process.Start(start) ?? throw new InvalidOperationException($"Nie można uruchomić {executable}.");
                var stdout = process.StandardOutput.ReadToEnd();
                var stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();
                return (process.ExitCode, stdout, stderr);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // try next interpreter name
            }
        }
        throw new InvalidOperationException("Nie znaleziono interpretera Python do testu alokatora Build ID.");
    }
}
