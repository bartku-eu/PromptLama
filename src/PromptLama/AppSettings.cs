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

    /// <summary>Kod języka interfejsu (np. "pl", "en"); puste = domyślny polski.</summary>
    public string Language { get; set; } = "pl";

    public bool ShowMessageTime { get; set; } = true;
    public bool ShowMessageStats { get; set; } = true;
    public bool ShowMessageStatsTooltip { get; set; }

    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }

    public List<OllamaProfile> Profiles { get; set; } = [];
    /// <summary>Pole historyczne (migracja); dziś wiele profili może być włączonych jednocześnie.</summary>
    public Guid? ActiveProfileId { get; set; }
    public Guid? DefaultModelProfileId { get; set; }
    public string DefaultModel { get; set; } = string.Empty;
    public GenerationOptions GenerationDefaults { get; set; } = new();
    public Dictionary<string, GenerationOptions> ModelOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public OllamaProfile GetActiveProfile()
    {
        if (Profiles.Count == 0)
        {
            var profile = new OllamaProfile
            {
                Id = Guid.NewGuid(),
                Name = UseDefaultServer ? Loc.T("Profile.DefaultLocal") : Loc.T("Profile.DefaultCustom"),
                UseDefaultServer = UseDefaultServer,
                Scheme = NormalizedScheme,
                Host = NormalizedHost,
                Port = NormalizedPort,
                Enabled = true
            };
            Profiles.Add(profile);
            ActiveProfileId = profile.Id;
        }
        var active = Profiles.FirstOrDefault(profile => profile.Id == ActiveProfileId) ?? Profiles[0];
        ActiveProfileId = active.Id;
        return active;
    }

    public void SyncLegacyFromActiveProfile()
    {
        var profile = GetActiveProfile();
        UseDefaultServer = profile.UseDefaultServer;
        Scheme = profile.Scheme;
        Host = profile.Host;
        Port = profile.Port;
    }

    public OllamaProfile? FindProfile(Guid id) => Profiles.FirstOrDefault(profile => profile.Id == id);

    public List<OllamaProfile> GetEnabledProfiles() => Profiles.Where(profile => profile.IsEnabled).ToList();

    public string ModelOverrideKey(Guid profileId, string model) => $"{profileId:N}|{model.Trim()}";

    public GenerationOptions ResolveModelOptions(Guid profileId, string model)
    {
        ModelOverrides.TryGetValue(ModelOverrideKey(profileId, model), out var custom);
        var defaults = GenerationDefaults;
        return new GenerationOptions
        {
            NumCtx = custom?.NumCtx ?? defaults.NumCtx,
            Temperature = custom?.Temperature ?? defaults.Temperature,
            TopP = custom?.TopP ?? defaults.TopP,
            TopK = custom?.TopK ?? defaults.TopK,
            Seed = custom?.Seed ?? defaults.Seed,
            RepeatPenalty = custom?.RepeatPenalty ?? defaults.RepeatPenalty,
            NumPredict = custom?.NumPredict ?? defaults.NumPredict
        };
    }

    public Dictionary<string, object?> BuildOllamaOptions(Guid profileId, string model)
    {
        var resolved = ResolveModelOptions(profileId, model);
        var options = new Dictionary<string, object?>();
        if (resolved.NumCtx is > 0) options["num_ctx"] = resolved.NumCtx.Value;
        if (resolved.Temperature is >= 0) options["temperature"] = resolved.Temperature.Value;
        if (resolved.TopP is >= 0) options["top_p"] = resolved.TopP.Value;
        if (resolved.TopK is > 0) options["top_k"] = resolved.TopK.Value;
        if (resolved.Seed is not null) options["seed"] = resolved.Seed.Value;
        if (resolved.RepeatPenalty is >= 0) options["repeat_penalty"] = resolved.RepeatPenalty.Value;
        if (resolved.NumPredict is > 0) options["num_predict"] = resolved.NumPredict.Value;
        return options;
    }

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
        Language = Language,
        ShowMessageTime = ShowMessageTime,
        ShowMessageStats = ShowMessageStats,
        ShowMessageStatsTooltip = ShowMessageStatsTooltip,
        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight,
        Profiles = Profiles.Select(profile => profile.Clone()).ToList(),
        ActiveProfileId = ActiveProfileId,
        DefaultModelProfileId = DefaultModelProfileId,
        DefaultModel = DefaultModel,
        GenerationDefaults = GenerationDefaults.Clone(),
        ModelOverrides = ModelOverrides.ToDictionary(pair => pair.Key, pair => pair.Value.Clone(), StringComparer.OrdinalIgnoreCase)
    };
}

internal sealed class OllamaProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Lokalny";
    public bool UseDefaultServer { get; set; } = true;
    public string Scheme { get; set; } = AppSettings.DefaultScheme;
    public string Host { get; set; } = AppSettings.DefaultHost;
    public int Port { get; set; } = AppSettings.DefaultPort;
    public string ApiKey { get; set; } = string.Empty;
    public bool IsCloud { get; set; }
    /// <summary>Czy profil jest włączony na liście modeli. Null w starym JSON = migracja z ActiveProfileId.</summary>
    public bool? Enabled { get; set; }
    [JsonIgnore] public bool IsEnabled => Enabled != false;
    /// <summary>Pole historyczne: domyślny model per profil (zastąpione globalnym DefaultModel).</summary>
    public string DefaultModel { get; set; } = string.Empty;
    public List<string> FavoriteModels { get; set; } = [];

    public override string ToString() => IsCloud ? Name + Loc.T("Profile.DisplayCloudSuffix") : UseDefaultServer ? Name + Loc.T("Profile.DisplayDefaultSuffix") : Name;

    public OllamaProfile Clone() => new()
    {
        Id = Id, Name = Name, UseDefaultServer = UseDefaultServer, Scheme = Scheme, Host = Host, Port = Port,
        ApiKey = ApiKey, IsCloud = IsCloud, Enabled = Enabled, DefaultModel = DefaultModel,
        FavoriteModels = FavoriteModels.ToList()
    };
}

internal sealed class GenerationOptions
{
    public int? NumCtx { get; set; }
    public double? Temperature { get; set; }
    public double? TopP { get; set; }
    public int? TopK { get; set; }
    public int? Seed { get; set; }
    public double? RepeatPenalty { get; set; }
    public int? NumPredict { get; set; }

    public GenerationOptions Clone() => new()
    {
        NumCtx = NumCtx, Temperature = Temperature, TopP = TopP, TopK = TopK,
        Seed = Seed, RepeatPenalty = RepeatPenalty, NumPredict = NumPredict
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
            if (string.IsNullOrWhiteSpace(settings.Language)) settings.Language = "pl";
            // Migracja starszych wersji: profil chmurowy nie miał jawnego typu.
            foreach (var profile in settings.Profiles)
            {
                var host = (profile.Host ?? string.Empty).Trim();
                if (!profile.IsCloud && (string.Equals(host, "ollama.com", StringComparison.OrdinalIgnoreCase) ||
                                         host.EndsWith(".ollama.com", StringComparison.OrdinalIgnoreCase)))
                {
                    profile.IsCloud = true;
                    profile.UseDefaultServer = false;
                    profile.Scheme = Uri.UriSchemeHttps;
                    profile.Host = "ollama.com";
                    profile.Port = 443;
                }
                profile.FavoriteModels ??= [];
                profile.DefaultModel ??= string.Empty;
                profile.Enabled ??= profile.Id == settings.ActiveProfileId;
            }
            if (settings.Profiles.Count == 0)
            {
                var defaultProfile = settings.GetActiveProfile();
                defaultProfile.Enabled = true;
            }
            if (!settings.Profiles.Any(profile => profile.IsEnabled))
                settings.Profiles[0].Enabled = true;
            if (settings.DefaultModelProfileId is null && string.IsNullOrWhiteSpace(settings.DefaultModel))
            {
                var legacyDefault = settings.Profiles.FirstOrDefault(profile => profile.Id == settings.ActiveProfileId && !string.IsNullOrWhiteSpace(profile.DefaultModel))
                    ?? settings.Profiles.FirstOrDefault(profile => profile.IsEnabled && !string.IsNullOrWhiteSpace(profile.DefaultModel));
                if (legacyDefault is not null)
                {
                    settings.DefaultModelProfileId = legacyDefault.Id;
                    settings.DefaultModel = legacyDefault.DefaultModel;
                }
            }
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
