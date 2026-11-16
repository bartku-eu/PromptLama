using System.Diagnostics;

namespace PromptLama;

internal static class PlatformServices
{
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "PromptLama");
    public static string HistoryFilePath => Path.Combine(DataDirectory, "chats.json");
    public static string SettingsFilePath => Path.Combine(DataDirectory, "settings.json");

    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https" or "mailto"))
            throw new InvalidOperationException("Nieobsługiwany rodzaj linku.");
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }
}
