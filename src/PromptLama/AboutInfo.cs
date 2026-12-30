using System.Reflection;

namespace PromptLama;

internal static class AboutInfo
{
    private const string Marker = " Build ";

    /// <summary>Rozdziela InformationalVersion na osobną wersję/fazę i Build ID.</summary>
    public static (string Version, string Build) ParseInformationalVersion(string? informationalVersion)
    {
        var value = informationalVersion?.Trim();
        if (string.IsNullOrEmpty(value)) return ("—", "—");

        var markerIndex = value.IndexOf(Marker, StringComparison.Ordinal);
        if (markerIndex <= 0 || markerIndex + Marker.Length >= value.Length)
            return (value, "—");

        var version = value[..markerIndex].Trim();
        var build = value[(markerIndex + Marker.Length)..].Trim();
        return (string.IsNullOrEmpty(version) ? "—" : version, string.IsNullOrEmpty(build) ? "—" : build);
    }

    public static (string Version, string Build) ReadCurrent()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString();
        return ParseInformationalVersion(informational);
    }
}
