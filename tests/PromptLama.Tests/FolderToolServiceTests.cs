using System.Text.Json;
using PromptLama;
using Xunit;

namespace PromptLama.Tests;

public class FolderToolServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "promptlama-tests-" + Guid.NewGuid().ToString("N"));

    public FolderToolServiceTests() => Directory.CreateDirectory(_root);
    public void Dispose() { try { Directory.Delete(_root, recursive: true); } catch { } }

    private static JsonElement Args(string json) => JsonDocument.Parse(json).RootElement.Clone();
    private static string Serialize(object value) => JsonSerializer.Serialize(value);

    [Fact]
    public async Task WriteAndRead_RoundTrip()
    {
        var service = new FolderToolService(_root, fullAccess: true, (_, _) => Task.FromResult(true));
        var write = Serialize(await service.ExecuteAsync("write_file", Args("{\"path\":\"notes/plan.md\",\"content\":\"# Plan\\nTreść\"}"), CancellationToken.None));
        Assert.Contains("\"status\":\"ok\"", write);
        var read = Serialize(await service.ExecuteAsync("read_file", Args("{\"path\":\"notes/plan.md\"}"), CancellationToken.None));
        Assert.Contains("# Plan", read);
        var list = Serialize(await service.ExecuteAsync("list_files", Args("{\"path\":\"notes\"}"), CancellationToken.None));
        Assert.Contains("plan.md", list);
    }

    [Fact]
    public async Task RestrictedWrite_AsksForConfirmation_AndHonorsDenial()
    {
        var asked = 0;
        var service = new FolderToolService(_root, fullAccess: false, (_, _) => { asked++; return Task.FromResult(false); });
        var result = Serialize(await service.ExecuteAsync("write_file", Args("{\"path\":\"a.txt\",\"content\":\"x\"}"), CancellationToken.None));
        Assert.Contains("denied", result);
        Assert.Equal(1, asked);
        Assert.False(File.Exists(Path.Combine(_root, "a.txt")));
    }

    [Fact]
    public async Task Delete_AlwaysAsks_EvenInFullAccess()
    {
        await File.WriteAllTextAsync(Path.Combine(_root, "old.txt"), "x");
        var asked = 0;
        var service = new FolderToolService(_root, fullAccess: true, (_, _) => { asked++; return Task.FromResult(true); });
        var result = Serialize(await service.ExecuteAsync("delete_file", Args("{\"path\":\"old.txt\"}"), CancellationToken.None));
        Assert.Equal(1, asked);
        Assert.Contains("deleted", result);
        Assert.False(File.Exists(Path.Combine(_root, "old.txt")));
    }

    [Fact]
    public async Task PathTraversal_IsRejected()
    {
        var service = new FolderToolService(_root, fullAccess: true, (_, _) => Task.FromResult(true));
        var result = Serialize(await service.ExecuteAsync("read_file", Args("{\"path\":\"../outside.txt\"}"), CancellationToken.None));
        Assert.Contains("error", result);
        Assert.Contains("poza wybrany folder", result);
    }
}
