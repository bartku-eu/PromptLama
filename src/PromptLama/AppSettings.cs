using System.Text.Json;
using System.Text.Json.Serialization;

namespace PromptLama;

/// <summary>
/// Ustawienia aplikacji PromptLama. Zapisywane w katalogu danych PromptLama,
/// niezależnie od jakiejkolwiek poprzedniej instalacji.
/// </summary>
internal sealed class AppSettings
{
    public const string DefaultScheme = "http";
    public const string DefaultHost = "localhost";
    public const int DefaultPort = 11434;

    public bool UseDefaultServer { get; set; } = true;
    public string Scheme { get; set; } = DefaultScheme;
    public string Host { get; set; } = DefaultHost;
    public int Port { get; set; } = DefaultPort;

    /// <summary>Nazwa wyświetlana w dymkach wiadomości użytkownika. Pusta oznacza „Ty”.</summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>Wybrany motyw aplikacji lub wariant śledzący wygląd systemu.</summary>
    public string Theme { get; set; } = ThemeManager.RetroLight;

    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }

    [JsonIgnore]
    public string NormalizedScheme =>
        string.Equals(Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;

    [JsonIgnore]
    public string NormalizedHost => string.IsNullOrWhiteSpace(Host) ? DefaultHost : Host.Trim();

    [JsonIgnore]
    public int NormalizedPort => Port is >= 1 and <= 65535 ? Port : DefaultPort;

    [JsonIgnore]
    public string NormalizedNickname => string.IsNullOrWhiteSpace(Nickname) ? string.Empty : Nickname.Trim();

    public Uri ToBaseAddress() => new UriBuilder(NormalizedScheme, NormalizedHost, NormalizedPort).Uri;

    public AppSettings Clone() => new()
    {
        UseDefaultServer = UseDefaultServer,
        Scheme = Scheme,
        Host = Host,
        Port = Port,
        Nickname = Nickname,
        Theme = Theme,
        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight
    };
}

/// <summary>
/// Trwały magazyn ustawień. Zapis jest atomowy: dane trafiają najpierw do pliku
/// tymczasowego, a dopiero potem zastępują plik docelowy, więc przerwanie procesu
/// nie zostawia uszkodzonej konfiguracji.
/// </summary>
internal static class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static AppSettings Load()
    {
        var path = PlatformServices.SettingsFilePath;
        try
        {
            if (!File.Exists(path))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new AppSettings();
            }

            var loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            if (loaded is null)
            {
                return new AppSettings();
            }

            // Normalizuj wartości, zanim trafią do interfejsu i połączenia.
            var settings = loaded.Clone();
            settings.Scheme = settings.NormalizedScheme;
            settings.Host = settings.NormalizedHost;
            settings.Port = settings.NormalizedPort;
            settings.Nickname = settings.NormalizedNickname;
            return settings;
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            // Uszkodzony lub niedostępny plik nie może blokować startu aplikacji.
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        var path = PlatformServices.SettingsFilePath;
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, json);

        if (File.Exists(path))
        {
            File.Replace(temporaryPath, path, null, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(temporaryPath, path);
        }
    }
}
