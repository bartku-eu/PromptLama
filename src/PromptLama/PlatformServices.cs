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
            throw new InvalidOperationException(Loc.T("Platform.UnsupportedLink"));
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    public static void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            throw new DirectoryNotFoundException($"Folder nie istnieje: {path}");

        if (OperatingSystem.IsLinux())
        {
            var info = new ProcessStartInfo("xdg-open") { UseShellExecute = false };
            info.ArgumentList.Add(path);
            Process.Start(info);
            return;
        }

        if (OperatingSystem.IsMacOS())
        {
            var info = new ProcessStartInfo("open") { UseShellExecute = false };
            info.ArgumentList.Add(path);
            Process.Start(info);
            return;
        }

        // Windows: powłoka otwiera folder w Eksploratorze plików.
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
