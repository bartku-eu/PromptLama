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

        var compactPicker = styles.Single(style => (string?)style.Attribute("Selector") == "Button.modelPicker.compact");
        var compactHeight = compactPicker.Elements(av + "Setter")
            .Single(setter => (string?)setter.Attribute("Property") == "Height");
        Assert.Equal("36", (string?)compactHeight.Attribute("Value"));

        var newChat = styles.Single(style => (string?)style.Attribute("Selector") == "Button.newchat");
        var newChatRadius = newChat.Elements(av + "Setter").Single(setter => (string?)setter.Attribute("Property") == "CornerRadius");
        Assert.Equal("12", (string?)newChatRadius.Attribute("Value"));

        var titlebarPicker = styles.Single(style => (string?)style.Attribute("Selector") == "Button.modelPicker.titlebar");
        var titlebarHeight = titlebarPicker.Elements(av + "Setter").Single(setter => (string?)setter.Attribute("Property") == "Height");
        Assert.Equal("28", (string?)titlebarHeight.Attribute("Value"));
    }

    [Fact]
    public void WindowContract_UsesHeaderlessTitleBarLayout()
    {
        var windowPath = Path.Combine(RepoRoot, "src", "PromptLama", "MainWindow.axaml");
        var document = XDocument.Load(windowPath);
        XNamespace av = "https://github.com/avaloniaui";
        var window = document.Root!;

        Assert.Equal("36", (string?)window.Attribute("ExtendClientAreaTitleBarHeightHint"));
        var text = File.ReadAllText(windowPath);
        Assert.DoesNotContain("Padding=\"22\"", text);
        Assert.DoesNotContain("Lokalny czat z Ollama", text);

        var titlebar = window.Descendants(av + "Grid").FirstOrDefault(grid =>
            (string?)grid.Attribute("Grid.Row") == "0" &&
            (string?)grid.Attribute("Grid.Column") == "1" &&
            (string?)grid.Attribute("ColumnDefinitions") == "*,Auto,Auto");
        Assert.NotNull(titlebar);
        var title = titlebar!.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "ChatTitle");
        Assert.Equal("17", (string?)title.Attribute("FontSize"));
        Assert.Equal("Left", (string?)title.Attribute("HorizontalAlignment"));
        Assert.Equal("8,0,16,0", (string?)title.Attribute("Margin"));

        var picker = titlebar.Descendants().Single(element => (string?)element.Attribute("Name") == "ModelPicker");
        Assert.Equal("True", (string?)picker.Attribute("Compact"));
        Assert.Equal("True", (string?)picker.Attribute("Titlebar"));
        Assert.Equal("False", (string?)picker.Attribute("ShowBrandIcon"));

        var refresh = titlebar.Descendants(av + "Button").Single(element => (string?)element.Attribute("Name") == "ConnectionButton");
        Assert.Equal("24", (string?)refresh.Attribute("Width"));
        Assert.Equal("24", (string?)refresh.Attribute("Height"));

        var chatView = window.Descendants(av + "Grid").Single(element => (string?)element.Attribute("Name") == "ChatView");
        Assert.Equal("*,Auto", (string?)chatView.Attribute("RowDefinitions"));
        Assert.DoesNotContain(chatView.Descendants(av + "Border"), border =>
            border.Descendants(av + "TextBlock").Any(textBlock => (string?)textBlock.Attribute("Name") == "ChatTitle"));

        var newChat = window.Descendants(av + "Button").Single(element => (string?)element.Attribute("Name") == "NewChatButton");
        Assert.Equal("0,10,0,0", (string?)newChat.Attribute("Margin"));
        var brand = window.Descendants(av + "Image").Single(element => (string?)element.Attribute("Name") == "BrandIcon");
        Assert.Equal("18", (string?)brand.Attribute("Width"));
        Assert.Equal("18", (string?)brand.Attribute("Height"));
        var rootGrid = window.Elements(av + "Grid").Single();
        Assert.Equal("284,*", (string?)rootGrid.Attribute("ColumnDefinitions"));

        var sidebarGrid = window.Descendants(av + "Grid").Single(element => (string?)element.Attribute("Margin") == "9,0,7,16");
        Assert.Equal("Auto,Auto,Auto,*", (string?)sidebarGrid.Attribute("RowDefinitions"));
        var settings = sidebarGrid.Descendants(av + "Button").Single(element => (string?)element.Attribute("Name") == "SettingsButton");
        Assert.Equal("Right", (string?)settings.Attribute("HorizontalAlignment"));
        Assert.Equal("28", (string?)settings.Attribute("Width"));
        Assert.Equal("28", (string?)settings.Attribute("Height"));
        Assert.Empty(settings.Descendants(av + "TextBlock"));
        Assert.DoesNotContain(sidebarGrid.Descendants(av + "TextBlock"), block => (string?)block.Attribute("Text") == "Ustawienia");
    }

    [Fact]
    public void SettingsContract_UsesFlatProfilesUniformHeightsAndFramelessBack()
    {
        var windowPath = Path.Combine(RepoRoot, "src", "PromptLama", "MainWindow.axaml");
        var document = XDocument.Load(windowPath);
        XNamespace av = "https://github.com/avaloniaui";
        var root = document.Root!;

        var back = root.Descendants(av + "Button").Single(button => (string?)button.Attribute("Name") == "BackToChatButton");
        Assert.Contains("nav", (string?)back.Attribute("Classes") ?? string.Empty);
        Assert.DoesNotContain("ghost", (string?)back.Attribute("Classes") ?? string.Empty);
        Assert.Equal("36", (string?)back.Attribute("Height"));

        ControlElement(root, av, "ComboBox", "ThemePicker", expectedHeight: "36");
        ControlElement(root, av, "TextBox", "NicknameInput", expectedHeight: "36");
        ControlElement(root, av, "ComboBox", "LanguagePicker", expectedHeight: "36");
        var defaultPicker = root.Descendants().Single(element => (string?)element.Attribute("Name") == "DefaultModelPicker");
        Assert.Equal("True", (string?)defaultPicker.Attribute("Compact"));
        var overridePicker = root.Descendants().Single(element => (string?)element.Attribute("Name") == "OverrideModelPicker");
        Assert.Equal("True", (string?)overridePicker.Attribute("Compact"));
        foreach (var name in new[] { "SaveGenerationDefaultsButton", "EditOverrideButton", "OverridesExpanderButton", "ClearOverrideButton", "AddProfileButton", "ProfileSaveButton", "ProfileTestButton", "ProfileCancelButton" })
            ControlElement(root, av, "Button", name, expectedHeight: "36");

        var profileList = root.Descendants(av + "StackPanel").Single(element => (string?)element.Attribute("Name") == "ProfileListPanel");
        Assert.Equal("0", (string?)profileList.Attribute("Spacing"));
        var grid = root.Descendants(av + "Grid").Single(element => (string?)element.Attribute("Grid.Row") == "1" && (string?)element.Attribute("ColumnDefinitions") == "196,*");
        var nav = grid.Elements(av + "StackPanel").Single(element => (string?)element.Attribute("Grid.Column") == "0");
        Assert.Equal("34,8,10,24", (string?)nav.Attribute("Margin"));
        var content = grid.Elements(av + "ScrollViewer").Single(element => (string?)element.Attribute("Grid.Column") == "1");
        Assert.Equal("10,8,34,26", (string?)content.Attribute("Margin"));
    }

    [Fact]
    public void AboutContract_UsesTwoPanePanelWithSeparateMetadataFields()
    {
        var windowPath = Path.Combine(RepoRoot, "src", "PromptLama", "MainWindow.axaml");
        var document = XDocument.Load(windowPath);
        XNamespace av = "https://github.com/avaloniaui";
        var root = document.Root!;

        var aboutPanel = root.Descendants(av + "StackPanel").Single(element => (string?)element.Attribute("Name") == "AboutPanel");
        var aboutXml = aboutPanel.ToString();
        Assert.DoesNotContain("261230018", aboutXml);
        Assert.DoesNotContain("Text=\"RC\"", aboutXml);
        Assert.DoesNotContain("AppVersionText", aboutXml);
        Assert.DoesNotContain("bartku.pl", aboutXml);
        Assert.DoesNotContain("BARTKU Dev Studio", aboutXml);
        Assert.DoesNotContain("facebook.com", aboutXml);
        Assert.DoesNotContain("twitter.com", aboutXml);
        Assert.DoesNotContain("x.com", aboutXml);
        Assert.DoesNotContain("instagram.com", aboutXml);
        Assert.DoesNotContain("#", aboutXml); // wyłącznie tokeny motywu z ThemeManager

        var paneGrid = aboutPanel.Descendants(av + "Grid").Single(element => (string?)element.Attribute("Name") == "AboutPaneGrid");
        Assert.Equal("1.5*,1,1*", (string?)paneGrid.Attribute("ColumnDefinitions"));
        Assert.Equal("AboutPaneGrid_SizeChanged", (string?)paneGrid.Attribute("SizeChanged"));
        Assert.Equal("card", (string?)paneGrid.Parent?.Attribute("Classes"));
        Assert.Equal("0", (string?)paneGrid.Parent?.Attribute("Padding"));

        var appPane = paneGrid.Descendants(av + "Grid").Single(element => (string?)element.Attribute("Name") == "AboutAppPane");
        Assert.Equal("Auto,Auto,*,Auto", (string?)appPane.Attribute("RowDefinitions"));
        var logo = appPane.Descendants(av + "Image").Single(element => (string?)element.Attribute("Name") == "AboutLogo");
        Assert.Equal("56", (string?)logo.Attribute("Width"));
        Assert.Equal("56", (string?)logo.Attribute("Height"));

        var versionLabel = appPane.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "AboutVersionLabel");
        var versionValue = appPane.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "AboutVersionValue");
        var buildLabel = appPane.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "AboutBuildLabel");
        var buildValue = appPane.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "AboutBuildValue");
        Assert.NotSame(versionValue.Parent, buildValue.Parent);
        Assert.NotSame(versionLabel.Parent, buildLabel.Parent);
        Assert.Equal("—", (string?)versionValue.Attribute("Text"));
        Assert.Equal("—", (string?)buildValue.Attribute("Text"));
        Assert.Contains(appPane.Descendants(av + "TextBlock"), block => (string?)block.Attribute("FontFamily") == "{DynamicResource PixelFont}");

        var creatorPane = paneGrid.Descendants(av + "Grid").Single(element => (string?)element.Attribute("Name") == "AboutCreatorPane");
        var creatorContent = creatorPane.Descendants(av + "StackPanel").Single(element => (string?)element.Attribute("Name") == "AboutCreatorContent");
        var linkStack = creatorContent.Elements(av + "StackPanel").Single(element => (string?)element.Attribute("Spacing") == "6");
        var linkNames = linkStack.Elements().Select(element => element.Attribute("Name")?.Value ?? string.Empty).ToArray();
        Assert.Equal(new[] { "AboutWebsiteButton", "AboutGitHubButton", "AboutFacebookSlot", "AboutXSlot" }, linkNames);

        var website = linkStack.Elements().ElementAt(0);
        var github = linkStack.Elements().ElementAt(1);
        Assert.Equal("Button", website.Name.LocalName);
        Assert.Equal("https://bartku.eu", (string?)website.Attribute("Tag"));
        Assert.Equal("https://bartku.eu", (string?)website.Attribute("ToolTip.Tip"));
        Assert.False(string.IsNullOrWhiteSpace((string?)website.Attribute("AutomationProperties.Name")));
        Assert.True(website.Descendants(av + "Path").Count() >= 2);
        Assert.Equal("Button", github.Name.LocalName);
        Assert.Equal("https://github.bartku.eu", (string?)github.Attribute("Tag"));
        Assert.Equal("https://github.bartku.eu", (string?)github.Attribute("ToolTip.Tip"));
        Assert.False(string.IsNullOrWhiteSpace((string?)github.Attribute("AutomationProperties.Name")));
        Assert.True(github.Descendants(av + "Path").Count() >= 2);

        var facebook = linkStack.Elements().ElementAt(2);
        var x = linkStack.Elements().ElementAt(3);
        Assert.Equal("Border", facebook.Name.LocalName);
        Assert.Equal("Border", x.Name.LocalName);
        Assert.Null(facebook.Attribute("Tag"));
        Assert.Null(x.Attribute("Tag"));
        Assert.Equal("{loc:Loc About.Soon}", (string?)facebook.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "AboutFacebookSoon").Attribute("Text"));
        Assert.Equal("{loc:Loc About.Soon}", (string?)x.Descendants(av + "TextBlock").Single(element => (string?)element.Attribute("Name") == "AboutXSoon").Attribute("Text"));
        Assert.False(string.IsNullOrWhiteSpace((string?)facebook.Attribute("AutomationProperties.Name")));
        Assert.False(string.IsNullOrWhiteSpace((string?)x.Attribute("AutomationProperties.Name")));

        Assert.NotNull(creatorContent.Descendants(av + "TextBlock").SingleOrDefault(element => (string?)element.Attribute("Name") == "AboutCopyrightText"));
        var technical = aboutPanel.Descendants(av + "WrapPanel").Single();
        Assert.Equal(3, technical.Elements(av + "TextBlock").Count());

        var code = File.ReadAllText(Path.Combine(RepoRoot, "src", "PromptLama", "MainWindow.axaml.cs"));
        Assert.Contains("AboutLogo.Source = logo", code);
        Assert.Contains("Loc.T(\"About.Tagline\")", code);
        Assert.Contains("DateTime.Now.Year", code);
        Assert.Contains("AboutPaneGrid_SizeChanged", code);

        var styles = XDocument.Load(Path.Combine(RepoRoot, "src", "PromptLama", "App.axaml"));
        var appStyles = styles.Descendants(av + "Style").ToList();
        Assert.Contains(appStyles, style => (string?)style.Attribute("Selector") == "Button.aboutLink");
        Assert.Contains(appStyles, style => (string?)style.Attribute("Selector") == "Button.aboutLink:focus-visible /template/ ContentPresenter#PART_ContentPresenter");
        Assert.Contains(appStyles, style => (string?)style.Attribute("Selector") == "Border.aboutLink");
    }

    private static void ControlElement(XElement root, XNamespace av, string typeName, string name, string expectedHeight)
    {
        var element = root.Descendants(av + typeName).Single(item => (string?)item.Attribute("Name") == name);
        Assert.Equal(expectedHeight, (string?)element.Attribute("Height"));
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
