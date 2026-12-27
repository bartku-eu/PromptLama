using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PromptLama;

/// <summary>
/// Lekki lokalny RAG: dzieli dokumenty folderu i załączników na fragmenty i wybiera najbardziej
/// pasujące do pytania (dopasowanie leksykalne; bez zewnętrznych usług).
/// </summary>
internal static class RagService
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".csv", ".json", ".xml", ".yaml", ".yml", ".log", ".cs", ".py", ".js", ".ts",
        ".html", ".htm", ".css", ".sql", ".xaml", ".csproj", ".props", ".ps1", ".sh", ".ini", ".cfg"
    };
    private static readonly string[] IgnoredDirectories = [".git", "node_modules", "bin", "obj", "Releases", "licenses"];
    private const int MaxFiles = 80;
    private const int MaxFileBytes = 512 * 1024;
    private const int ChunkSize = 900;

    private static readonly Dictionary<string, float[]> EmbeddingCache = LoadEmbeddingCache();
    private static readonly object EmbeddingCacheLock = new();

    private static Dictionary<string, float[]> LoadEmbeddingCache()
    {
        try
        {
            var path = Path.Combine(PlatformServices.DataDirectory, "rag-embeddings.json");
            if (File.Exists(path))
                return JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(path)) ?? new(StringComparer.Ordinal);
        }
        catch { }
        return new(StringComparer.Ordinal);
    }

    private static void SaveEmbeddingCache()
    {
        try
        {
            Directory.CreateDirectory(PlatformServices.DataDirectory);
            var path = Path.Combine(PlatformServices.DataDirectory, "rag-embeddings.json");
            var temp = path + ".tmp";
            lock (EmbeddingCacheLock) File.WriteAllText(temp, JsonSerializer.Serialize(EmbeddingCache));
            File.Move(temp, path, overwrite: true);
        }
        catch { }
    }

    private static string ChunkKey(string model, string text)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(model + "\n" + text));
        return Convert.ToHexString(hash);
    }

    private static double Cosine(float[] a, float[] b)
    {
        if (a.Length == 0 || a.Length != b.Length) return 0;
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++) { dot += a[i] * b[i]; normA += a[i] * a[i]; normB += b[i] * b[i]; }
        return normA <= 0 || normB <= 0 ? 0 : dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    public static async Task<string> BuildContextAsync(
        string? folderPath,
        IReadOnlyList<SelectedAttachment> attachments,
        string query,
        CancellationToken cancellationToken,
        Func<IReadOnlyList<string>, Task<IReadOnlyList<float[]>>>? embed = null,
        string? embeddingModel = null)
    {
        if (string.IsNullOrWhiteSpace(query)) return string.Empty;
        var terms = Regex.Matches(query.ToLowerInvariant(), @"[\p{L}\p{N}]{3,}")
            .Select(match => match.Value).Where(term => term.Length >= 3).Distinct().ToArray();
        if (terms.Length == 0) return string.Empty;

        var chunks = new List<(string Source, string Text)>();
        if (!string.IsNullOrWhiteSpace(folderPath) && Directory.Exists(folderPath))
            await CollectFolderAsync(folderPath, chunks, cancellationToken);
        foreach (var attachment in attachments)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (attachment.IsImage) continue;
                var text = attachment.IsPdf
                    ? await PdfAttachmentService.ExtractPdfTextAsync(attachment.Path, cancellationToken)
                    : await File.ReadAllTextAsync(attachment.Path, cancellationToken);
                AddChunks(attachment.Name, text, chunks);
            }
            catch { /* Pomijamy nieczytelne załączniki. */ }
        }

        if (chunks.Count == 0) return string.Empty;

        string Format(IEnumerable<(string Source, string Text)> items)
        {
            var text = new StringBuilder();
            text.AppendLine("Kontekst z lokalnych dokumentów (RAG) — użyj go, jeśli pomaga odpowiedzieć; nie wymyślaj treści spoza niego:");
            foreach (var (source, chunkText) in items)
            {
                text.AppendLine($"--- Fragment z: {source} ---");
                text.AppendLine(chunkText.Trim());
                text.AppendLine("--- Koniec fragmentu ---");
            }
            var output = text.ToString();
            return output.Length > 6000 ? output[..6000] : output;
        }

        if (embed is not null)
        {
            try
            {
                var modelKey = string.IsNullOrWhiteSpace(embeddingModel) ? "default" : embeddingModel;
                var keys = new string[chunks.Count];
                var missing = new Dictionary<string, string>(StringComparer.Ordinal);
                lock (EmbeddingCacheLock)
                {
                    for (var i = 0; i < chunks.Count; i++)
                    {
                        keys[i] = ChunkKey(modelKey, chunks[i].Text);
                        if (!EmbeddingCache.ContainsKey(keys[i])) missing[keys[i]] = chunks[i].Text;
                    }
                }
                if (missing.Count > 0)
                {
                    var items = missing.ToArray();
                    for (var offset = 0; offset < items.Length; offset += 16)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var batch = items.Skip(offset).Take(16).ToArray();
                        var vectors = await embed(batch.Select(pair => pair.Value).ToArray());
                        lock (EmbeddingCacheLock)
                            for (var i = 0; i < Math.Min(vectors.Count, batch.Length); i++) EmbeddingCache[batch[i].Key] = vectors[i];
                    }
                    SaveEmbeddingCache();
                }
                var queryVectors = await embed([query]);
                if (queryVectors.Count > 0)
                {
                    var queryVector = queryVectors[0];
                    var ranked = new List<(double Score, (string Source, string Text) Chunk)>();
                    lock (EmbeddingCacheLock)
                    {
                        for (var i = 0; i < chunks.Count; i++)
                            if (EmbeddingCache.TryGetValue(keys[i], out var vector))
                                ranked.Add((Cosine(queryVector, vector), chunks[i]));
                    }
                    var top = ranked.OrderByDescending(item => item.Score).Take(4).Where(item => item.Score > 0.12).Select(item => item.Chunk).ToList();
                    if (top.Count > 0) return Format(top);
                }
            }
            catch (OperationCanceledException) { throw; }
            catch { /* fallback do wyszukiwania leksykalnego */ }
        }

        var scored = new List<(int Score, int Order, string Source, string Text)>();
        for (var index = 0; index < chunks.Count; index++)
        {
            var (source, text) = chunks[index];
            var lower = text.ToLowerInvariant();
            var score = terms.Sum(term => CountOccurrences(lower, term));
            if (score > 0) scored.Add((score, index, source, text));
        }
        var selected = (scored.Count > 0
                ? scored.OrderByDescending(item => item.Score).ThenBy(item => item.Order)
                : chunks.Select((chunk, index) => (0, index, chunk.Source, chunk.Text)))
            .Take(4).ToList();
        if (selected.Count == 0) return string.Empty;

        return Format(selected.Select(item => (item.Source, item.Text)));
    }

    private static async Task CollectFolderAsync(string root, List<(string Source, string Text)> chunks, CancellationToken token)
    {
        var files = EnumerateFiles(root, 0).Take(MaxFiles).ToArray();
        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var info = new FileInfo(file);
                if (info.Length > MaxFileBytes) continue;
                var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                if (Path.GetExtension(file).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    var pdfText = await PdfAttachmentService.ExtractPdfTextAsync(file, token);
                    AddChunks(relative, pdfText, chunks);
                }
                else
                {
                    AddChunks(relative, await File.ReadAllTextAsync(file, token), chunks);
                }
            }
            catch { /* Pomijamy nieczytelne pliki. */ }
        }
    }

    private static IEnumerable<string> EnumerateFiles(string directory, int depth)
    {
        if (depth > 5) yield break;
        IEnumerable<string> files;
        try { files = Directory.EnumerateFiles(directory); } catch { yield break; }
        foreach (var file in files)
        {
            var ext = Path.GetExtension(file);
            if (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || TextExtensions.Contains(ext)) yield return file;
        }
        IEnumerable<string> directories;
        try { directories = Directory.EnumerateDirectories(directory); } catch { yield break; }
        foreach (var child in directories)
        {
            var name = Path.GetFileName(child);
            if (IgnoredDirectories.Contains(name, StringComparer.OrdinalIgnoreCase) || name.StartsWith('.')) continue;
            foreach (var file in EnumerateFiles(child, depth + 1)) yield return file;
        }
    }

    private static void AddChunks(string source, string text, List<(string Source, string Text)> chunks)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        text = Regex.Replace(text, @"\r\n?", "\n");
        for (var offset = 0; offset < text.Length && chunks.Count < 400; offset += ChunkSize)
        {
            var length = Math.Min(ChunkSize, text.Length - offset);
            var piece = text.Substring(offset, length).Trim();
            if (piece.Length > 30) chunks.Add((source, piece));
        }
    }

    private static int CountOccurrences(string text, string term)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(term, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += term.Length;
            if (count > 20) break;
        }
        return count;
    }
}
