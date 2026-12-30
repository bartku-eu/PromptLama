using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace PromptLama;

public sealed record LanguageInfo(string Code, string DisplayName);

/// <summary>
/// Słowniki językowe aplikacji. Języki są odkrywane automatycznie z plików JSON
/// w zasobach osadzonych (Languages/*.json) oraz opcjonalnie z katalogu Languages/
/// obok pliku wykonywalnego. Dodanie języka = dodanie pliku z tłumaczeniami.
/// </summary>
public sealed class Localizer : INotifyPropertyChanged
{
    private const string ResourcePrefix = "PromptLama.Languages.";
    private readonly Dictionary<string, Dictionary<string, string>> _catalogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LanguageInfo> _languages = [];
    private string _currentCode = "pl";

    public static Localizer Instance { get; } = new();

    public IReadOnlyList<LanguageInfo> Languages => _languages;
    public string CurrentLanguage => _currentCode;
    public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo(_currentCode);
    public string this[string key] => Get(key);

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    private Localizer()
    {
        LoadCatalogResources();
        LoadExternalCatalogs();
        if (_catalogs.Count == 0)
            _catalogs["pl"] = new Dictionary<string, string>(StringComparer.Ordinal) { ["@language"] = "Polski" };

        foreach (var code in _catalogs.Keys.OrderBy(code => code == "pl" ? 0 : code == "en" ? 1 : 2).ThenBy(code => code, StringComparer.OrdinalIgnoreCase))
        {
            var name = _catalogs[code].TryGetValue("@language", out var display) && !string.IsNullOrWhiteSpace(display)
                ? display
                : code.ToUpperInvariant();
            _languages.Add(new LanguageInfo(code, name));
        }
    }

    public bool SetLanguage(string? code, bool notify = true)
    {
        var resolved = ResolveAvailableCode(code);
        if (!notify && _catalogs.ContainsKey(resolved))
        {
            _currentCode = resolved;
            return true;
        }
        if (string.Equals(_currentCode, resolved, StringComparison.OrdinalIgnoreCase))
            return false;

        _currentCode = resolved;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public string ResolveLanguage(string? code) => ResolveAvailableCode(code);

    public string Get(string key, params object?[] args) => GetForLanguage(_currentCode, key, args);

    public string GetForLanguage(string language, string key, params object?[] args)
    {
        var code = ResolveAvailableCode(language);
        if (!_catalogs.TryGetValue(code, out var catalog) || !catalog.TryGetValue(key, out var template))
        {
            if (!_catalogs.TryGetValue("pl", out var fallback) || !fallback.TryGetValue(key, out template))
                template = key;
        }
        if (args.Length == 0) return template;
        try
        {
            return string.Format(CultureInfo.GetCultureInfo(code), template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    internal IReadOnlyCollection<string> Keys(string code)
        => _catalogs.TryGetValue(code, out var catalog) ? catalog.Keys.Where(key => key != "@language").ToArray() : [];

    internal bool HasLanguage(string code) => _catalogs.ContainsKey(code);

    private string ResolveAvailableCode(string? code)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            var trimmed = code.Trim();
            if (_catalogs.ContainsKey(trimmed)) return trimmed.ToLowerInvariant();
            var separator = trimmed.IndexOfAny(['-', '_']);
            if (separator > 0)
            {
                var prefix = trimmed[..separator];
                if (_catalogs.ContainsKey(prefix)) return prefix.ToLowerInvariant();
            }
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            var culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            if (_catalogs.ContainsKey(culture)) return culture.ToLowerInvariant();
        }
        return _catalogs.ContainsKey("pl") ? "pl" : _catalogs.Keys.First().ToLowerInvariant();
    }

    private void LoadCatalogResources()
    {
        var assembly = typeof(Localizer).Assembly;
        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(ResourcePrefix, StringComparison.Ordinal) ||
                !resourceName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                continue;

            var code = resourceName[ResourcePrefix.Length..^".json".Length];
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null) ReadCatalog(code, stream);
        }
    }

    private void LoadExternalCatalogs()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Languages");
        if (!Directory.Exists(directory)) return;

        foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
        {
            var code = Path.GetFileNameWithoutExtension(file);
            try
            {
                using var stream = File.OpenRead(file);
                ReadCatalog(code, stream);
            }
            catch
            {
                // Niepoprawny plik językowy nie może zablokować startu aplikacji.
            }
        }
    }

    private void ReadCatalog(string code, Stream stream)
    {
        if (string.IsNullOrWhiteSpace(code)) return;
        try
        {
            using var document = JsonDocument.Parse(stream);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return;

            var catalog = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String)
                    catalog[property.Name] = property.Value.GetString() ?? string.Empty;
            }
            if (catalog.Count > 0)
                _catalogs[code.ToLowerInvariant()] = catalog;
        }
        catch (JsonException)
        {
            // Uszkodzony słownik jest pomijany.
        }
    }
}

/// <summary>Krótki helper dla tekstów budowanych w kodzie.</summary>
public static class Loc
{
    public static string T(string key, params object?[] args) => Localizer.Instance.Get(key, args);
}

/// <summary>XAML: Text="{loc:Loc Settings.Title}" — wiąże tekst z aktywnym językiem.</summary>
public sealed class LocExtension : MarkupExtension
{
    public LocExtension(string key) => Key = key;

    public string Key { get; set; }

    public override object ProvideValue(IServiceProvider serviceProvider)
        => new Binding($"[{Key}]") { Source = Localizer.Instance, Mode = BindingMode.OneWay };
}
