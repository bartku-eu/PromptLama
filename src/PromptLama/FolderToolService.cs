using System.Text;
using System.Text.Json;

namespace PromptLama;

/// <summary>
/// Narzędzia plikowe dla folderu wybranego przez użytkownika. Ścieżki są zawsze względne
/// i ograniczone do katalogu głównego (blokada .. i symlinków poza folderem).
/// </summary>
internal sealed class FolderToolService
{
    private const int MaxReadBytes = 512 * 1024;
    private static readonly string[] IgnoredDirectories = [".git", "node_modules", "bin", "obj", "Releases"];

    private readonly string _root;
    private readonly bool _fullAccess;
    private readonly Func<string, string, Task<bool>> _confirm;

    public FolderToolService(string root, bool fullAccess, Func<string, string, Task<bool>> confirm)
    {
        _root = Path.GetFullPath(root);
        _fullAccess = fullAccess;
        _confirm = confirm;
    }

    public string Root => _root;

    public async Task<object> ExecuteAsync(string name, JsonElement arguments, CancellationToken cancellationToken)
    {
        try
        {
            return name switch
            {
                "list_files" => ListFiles(arguments),
                "read_file" => ReadFile(arguments),
                "write_file" => await WriteFileAsync(arguments, cancellationToken),
                "delete_file" => await DeleteFileAsync(arguments, cancellationToken),
                _ => new { error = $"Nieobsługiwane narzędzie: {name}." }
            };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            return new { error = exception.Message };
        }
    }

    private object ListFiles(JsonElement arguments)
    {
        var relative = GetString(arguments, "path", ".") ?? ".";
        var directory = ResolvePath(relative);
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException($"Folder nie istnieje: {relative}");
        var entries = new List<object>();
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory).Take(500))
        {
            var attributes = File.GetAttributes(entry);
            var isDirectory = attributes.HasFlag(FileAttributes.Directory);
            var name = Path.GetFileName(entry);
            if (isDirectory && IgnoredDirectories.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
            long size = 0;
            if (!isDirectory) try { size = new FileInfo(entry).Length; } catch { }
            entries.Add(new
            {
                name,
                path = Path.GetRelativePath(_root, entry).Replace('\\', '/'),
                type = isDirectory ? "directory" : "file",
                size
            });
        }
        return new { path = relative, entries };
    }

    private object ReadFile(JsonElement arguments)
    {
        var relative = GetString(arguments, "path", null) ?? throw new InvalidOperationException("Podaj ścieżkę pliku (path).");
        var file = ResolvePath(relative);
        if (!File.Exists(file)) throw new FileNotFoundException($"Plik nie istnieje: {relative}");
        var info = new FileInfo(file);
        if (info.Length > MaxReadBytes) throw new InvalidOperationException($"Plik jest za duży do odczytu ({info.Length} B, limit {MaxReadBytes} B).");
        var bytes = File.ReadAllBytes(file);
        var content = Encoding.UTF8.GetString(bytes);
        if (content.Contains('\0')) throw new InvalidOperationException("To plik binarny; odczyt tekstowy nie jest możliwy.");
        return new { path = relative, size = bytes.Length, content };
    }

    private async Task<object> WriteFileAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        var relative = GetString(arguments, "path", null) ?? throw new InvalidOperationException("Podaj ścieżkę pliku (path).");
        var content = GetString(arguments, "content", null) ?? string.Empty;
        var file = ResolvePath(relative);
        var isNew = !File.Exists(file);
        if (!_fullAccess)
        {
            var preview = content.Length > 700 ? content[..700] + "\n…" : content;
            var approved = await _confirm(
                isNew ? "Zapisać nowy plik?" : "Zapisać zmiany w pliku?",
                $"Model chce {(isNew ? "utworzyć" : "nadpisać")} plik:\n{Path.GetRelativePath(_root, file)}\n\n{preview}");
            if (!approved) return new { status = "denied", message = "Użytkownik odrzucił zapis pliku." };
        }
        var directory = Path.GetDirectoryName(file);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(file, content, cancellationToken);
        return new { status = "ok", path = Path.GetRelativePath(_root, file).Replace('\\', '/'), isNew, bytes = Encoding.UTF8.GetByteCount(content) };
    }

    private async Task<object> DeleteFileAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        var relative = GetString(arguments, "path", null) ?? throw new InvalidOperationException("Podaj ścieżkę pliku (path).");
        var file = ResolvePath(relative);
        if (!File.Exists(file)) throw new FileNotFoundException($"Plik nie istnieje: {relative}");
        var approved = await _confirm("Usunąć plik?",
            $"Model chce trwale usunąć plik:\n{Path.GetRelativePath(_root, file)}\n\nTej operacji nie można cofnąć.");
        if (!approved) return new { status = "denied", message = "Użytkownik odrzucił usunięcie pliku." };
        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(file);
        return new { status = "ok", deleted = Path.GetRelativePath(_root, file).Replace('\\', '/') };
    }

    private string ResolvePath(string relative)
    {
        if (string.IsNullOrWhiteSpace(relative)) relative = ".";
        var candidate = Path.GetFullPath(Path.Combine(_root, relative));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        if (!candidate.Equals(_root, comparison) && !candidate.StartsWith(rootWithSeparator, comparison))
            throw new InvalidOperationException("Ścieżka wykracza poza wybrany folder.");
        // Sprawdź symlinki: ścieżka rzeczywista nadal musi być w folderze.
        if (File.Exists(candidate))
        {
            var real = new FileInfo(candidate).ResolveLinkTarget(true)?.FullName;
            if (real is not null && !real.StartsWith(rootWithSeparator, comparison) && !real.Equals(_root, comparison))
                throw new InvalidOperationException("Ścieżka (symlink) wykracza poza wybrany folder.");
        }
        return candidate;
    }

    private static string? GetString(JsonElement arguments, string name, string? fallback)
    {
        if (arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String)
            return element.GetString();
        return fallback;
    }
}
