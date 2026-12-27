using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;

namespace PromptLama;

internal static class ThemeManager
{
    public const string RetroLight = "RetroLama Light";
    public const string RetroDark = "RetroLama Dark";
    public const string ModernLight = "ModernLama Light";
    public const string ModernDark = "ModernLama Dark";
    public const string RetroSystem = "System (RetroLama)";
    public const string ModernSystem = "System (ModernLama)";

    private static readonly string[] PaletteColors =
    [
        "#000000", "#1B1B16", "#2A2A24", "#2F5A8F", "#32322A", "#33332B", "#3A3A33", "#3E6DA6",
        "#4A7420", "#5A5A4E", "#5E8C2C", "#5F5F55", "#6F6F63", "#7A7A6E", "#7CB342", "#8C2F22",
        "#8E8E82", "#A6D065", "#A8402F", "#A9D268", "#B04637", "#B0D276", "#B3B1A2", "#B7DE7C",
        "#BBB8A8", "#BFDD8B", "#C08A2E", "#C4C2B4", "#C9C6B6", "#CBE59B", "#D6D4C8", "#D8D6C8",
        "#DBE9C2", "#DDDBCF", "#DEDCCF", "#E4E2D8", "#E4EDF7", "#E6F0D3", "#E7E5D8", "#E9E7DC",
        "#E9F2DC", "#EDEBE0", "#EDF3E2", "#EFF5E4", "#F0EFE7", "#F2F1EA", "#F3F2EA", "#F5F4EE",
        "#F6D9D3", "#FAFAF5", "#FFFFFF", "#26261F", "#D8D6C8"
    ];

    private static readonly IReadOnlyDictionary<string, string> RetroDarkColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["#000000"] = "#000000", ["#1B1B16"] = "#F0F0E8", ["#2A2A24"] = "#D8D9CE",
        ["#2F5A8F"] = "#A7C8F0", ["#32322A"] = "#30372F", ["#33332B"] = "#353B33",
        ["#3A3A33"] = "#D1D2C7", ["#3E6DA6"] = "#9DBCEB", ["#4A7420"] = "#B6DC82",
        ["#5A5A4E"] = "#C3C5B8", ["#5E8C2C"] = "#B0D978", ["#5F5F55"] = "#BFC0B4",
        ["#6F6F63"] = "#B1B2A6", ["#7A7A6E"] = "#A5A69A", ["#7CB342"] = "#A9D76C",
        ["#8C2F22"] = "#F2A093", ["#8E8E82"] = "#96998D", ["#A6D065"] = "#A6D065",
        ["#A8402F"] = "#F28C7A", ["#A9D268"] = "#A9D268", ["#B04637"] = "#F28C7A",
        ["#B0D276"] = "#A8D271", ["#B3B1A2"] = "#858B80", ["#B7DE7C"] = "#B7DE7C",
        ["#BBB8A8"] = "#596052", ["#BFDD8B"] = "#BFDD8B", ["#C08A2E"] = "#E5B65A",
        ["#C4C2B4"] = "#858B80", ["#C9C6B6"] = "#555D51", ["#CBE59B"] = "#607E42",
        ["#D6D4C8"] = "#454C43", ["#D8D6C8"] = "#D8D6C8", ["#DBE9C2"] = "#3C4A32",
        ["#DDDBCF"] = "#41483F", ["#DEDCCF"] = "#454C43", ["#E4E2D8"] = "#3A4139",
        ["#E4EDF7"] = "#2F3E50", ["#E6F0D3"] = "#34422D", ["#E7E5D8"] = "#E7E5D8",
        ["#E9E7DC"] = "#3B423A", ["#E9F2DC"] = "#35432D", ["#EDEBE0"] = "#333A32",
        ["#EDF3E2"] = "#34422D", ["#EFF5E4"] = "#2F3A2C", ["#F0EFE7"] = "#2D342C",
        ["#F2F1EA"] = "#20251F", ["#F3F2EA"] = "#242A23", ["#F5F4EE"] = "#1B211C",
        ["#F6D9D3"] = "#592B27", ["#FAFAF5"] = "#171A17", ["#FFFFFF"] = "#202520",
        ["#26261F"] = "#1D211C"
    };

    private static readonly IReadOnlyDictionary<string, string> ModernLightOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["#1B1B16"] = "#1D2922", ["#3A3A33"] = "#405047", ["#5A5A4E"] = "#59675D",
        ["#5E8C2C"] = "#648F3D", ["#5F5F55"] = "#5B685E", ["#6F6F63"] = "#69776D",
        ["#7A7A6E"] = "#748077", ["#7CB342"] = "#76A94B", ["#8E8E82"] = "#879389",
        ["#CBE59B"] = "#CBE9AC", ["#DDDBCF"] = "#DCE4DC", ["#DEDCCF"] = "#D9E1D9",
        ["#E4E2D8"] = "#DAE2DA", ["#E6F0D3"] = "#E5F2DC", ["#EFF5E4"] = "#ECF5E7",
        ["#F2F1EA"] = "#EEF1EB", ["#F3F2EA"] = "#F0F3EE", ["#FAFAF5"] = "#F7F8F5"
    };

    private static readonly IReadOnlyDictionary<string, string> ModernDarkOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["#1B1B16"] = "#E7F0E8", ["#2A2A24"] = "#D0DDD2", ["#3A3A33"] = "#CCD8CE",
        ["#5A5A4E"] = "#B3C0B6", ["#5E8C2C"] = "#A5D57D", ["#5F5F55"] = "#AFBDB2",
        ["#6F6F63"] = "#A5B4A9", ["#7A7A6E"] = "#98A99E", ["#7CB342"] = "#91C968",
        ["#B3B1A2"] = "#75847A", ["#C4C2B4"] = "#75847A",
        ["#8E8E82"] = "#84968A", ["#CBE59B"] = "#496442", ["#DDDBCF"] = "#3B4A3F",
        ["#DEDCCF"] = "#414F44", ["#E4E2D8"] = "#36443A", ["#E6F0D3"] = "#354936",
        ["#EFF5E4"] = "#29392D", ["#F2F1EA"] = "#1D2821", ["#F3F2EA"] = "#222E25",
        ["#FAFAF5"] = "#141C17", ["#FFFFFF"] = "#253128"
    };

    private static readonly IReadOnlyDictionary<string, string> NoirColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["#000000"] = "#000000", ["#1B1B16"] = "#F2EFE7", ["#2A2A24"] = "#D8D3C8",
        ["#2F5A8F"] = "#9DA7B5", ["#32322A"] = "#141416", ["#33332B"] = "#23211D",
        ["#3A3A33"] = "#CFC8BA", ["#3E6DA6"] = "#AAB4C2", ["#4A7420"] = "#D4AF37",
        ["#5A5A4E"] = "#B3AC9E", ["#5E8C2C"] = "#C9A227", ["#5F5F55"] = "#A9A294",
        ["#6F6F63"] = "#999285", ["#7A7A6E"] = "#928B7E", ["#7CB342"] = "#D4AF37",
        ["#8C2F22"] = "#E07A6A", ["#8E8E82"] = "#7E786D", ["#A6D065"] = "#D4AF37",
        ["#A8402F"] = "#E07A6A", ["#A9D268"] = "#D4AF37", ["#B04637"] = "#E07A6A",
        ["#B0D276"] = "#4A3C1A", ["#B3B1A2"] = "#6A6459", ["#B7DE7C"] = "#D4AF37",
        ["#BBB8A8"] = "#4A453D", ["#BFDD8B"] = "#4A3C1A", ["#C08A2E"] = "#D4AF37",
        ["#C4C2B4"] = "#6A6459", ["#C9C6B6"] = "#4A453D", ["#CBE59B"] = "#3B3016",
        ["#D6D4C8"] = "#3A362F", ["#D8D6C8"] = "#D8D2C4", ["#DBE9C2"] = "#3A3018",
        ["#DDDBCF"] = "#3A362F", ["#DEDCCF"] = "#34312B", ["#E4E2D8"] = "#2C2A26",
        ["#E4EDF7"] = "#2A2A33", ["#E6F0D3"] = "#332B16", ["#E7E5D8"] = "#E7E2D6",
        ["#E9E7DC"] = "#27241F", ["#E9F2DC"] = "#2B2515", ["#EDEBE0"] = "#23211D",
        ["#EDF3E2"] = "#2A2415", ["#EFF5E4"] = "#1B1A17", ["#F0EFE7"] = "#1F1D19",
        ["#F2F1EA"] = "#121214", ["#F3F2EA"] = "#161618", ["#F5F4EE"] = "#0E0E10",
        ["#F6D9D3"] = "#4A2622", ["#FAFAF5"] = "#0A0A0B", ["#FFFFFF"] = "#1A1A1D",
        ["#26261F"] = "#0E0E10"
    };

    private static readonly Lazy<WindowIcon> ModernWindowIcon = new(
        () => new WindowIcon(AssetLoader.Open(new Uri("avares://PromptLama/PromptLama.ico"))));
    private static readonly Lazy<WindowIcon> RetroWindowIcon = new(
        () => new WindowIcon(AssetLoader.Open(new Uri("avares://PromptLama/PromptLama_Retro.ico"))));

    private static string _selection = RetroLight;
    private static bool _noir;
    private static bool _systemMonitorAttached;

    public static event EventHandler? ThemeChanged;

    public static bool IsModern => _selection.Contains("ModernLama", StringComparison.OrdinalIgnoreCase);
    public static bool IsNoir => _noir;
    public static string Selection => _selection;

    public static void SetNoir(bool enabled)
    {
        if (_noir == enabled) return;
        _noir = enabled;
        Apply(_selection);
    }

    /// <summary>Ikona okna dopasowana do rodziny motywu. Ikona pliku EXE pozostaje Modern.</summary>
    public static WindowIcon WindowIcon => IsModern ? ModernWindowIcon.Value : RetroWindowIcon.Value;

    public static void Apply(string? selection)
    {
        var app = Application.Current;
        if (app is null) return;

        _selection = Normalize(selection);
        AttachSystemThemeMonitor(app);

        var isSystem = _selection is RetroSystem or ModernSystem;
        var isDark = _noir || _selection == RetroDark || _selection == ModernDark ||
                     (isSystem && app.PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark);
        var isModern = IsModern;

        app.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        foreach (var color in PaletteColors.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var value = color;
            if (isDark && RetroDarkColors.TryGetValue(color, out var darkValue)) value = darkValue;

            var overrides = isDark ? ModernDarkOverrides : ModernLightOverrides;
            if (isModern && overrides.TryGetValue(color, out var modernValue)) value = modernValue;

            if (_noir && NoirColors.TryGetValue(color, out var noirValue)) value = noirValue;

            app.Resources[$"C_{color[1..]}"] = new SolidColorBrush(Color.Parse(value));
        }

        app.Resources["RetroFont"] = new FontFamily(isModern ? "Segoe UI" : "avares://PromptLama/Assets#Space Mono");
        app.Resources["PixelFont"] = new FontFamily(isModern ? "Segoe UI Semibold" : "avares://PromptLama/Assets#Pixelify Sans");
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    public static IBrush BrushFor(string color)
    {
        if (Application.Current is { } app &&
            app.Resources.TryGetResource($"C_{color.TrimStart('#')}", null, out var resource) &&
            resource is IBrush brush)
        {
            return brush;
        }

        return Brush.Parse(color);
    }

    public static string Normalize(string? selection) => selection switch
    {
        RetroDark => RetroDark,
        ModernLight => ModernLight,
        ModernDark => ModernDark,
        RetroSystem => RetroSystem,
        ModernSystem => ModernSystem,
        _ => RetroLight
    };

    private static void AttachSystemThemeMonitor(Application app)
    {
        if (_systemMonitorAttached || app.PlatformSettings is not { } platformSettings) return;

        platformSettings.ColorValuesChanged += (_, _) =>
        {
            if (_selection is not (RetroSystem or ModernSystem)) return;
            Dispatcher.UIThread.Post(() => Apply(_selection));
        };
        _systemMonitorAttached = true;
    }
}
