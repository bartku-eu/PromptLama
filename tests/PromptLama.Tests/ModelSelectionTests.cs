using System.Text.Json;
using PromptLama;
using Xunit;

namespace PromptLama.Tests;

public class ModelSelectionTests
{
    private static ModelChoice Choice(string profile, string model, string profileName = "Lokalna", bool cloud = false)
        => new(profile, model, profileName, cloud);

    [Fact]
    public void FilterAndOrderModels_PutsFavoritesFirst_AndKeepsOrder()
    {
        var models = new[] { Choice("p", "qwen2.5:1.5b"), Choice("p", "llama3.2-vision:11b"), Choice("p", "deepseek-r1:8b") };
        var favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { models[2].Key, models[1].Key };

        var result = ModelPickerControl.FilterAndOrderModels(models, favorites, "");

        Assert.Equal(new[] { "llama3.2-vision:11b", "deepseek-r1:8b", "qwen2.5:1.5b" }, result.Select(item => item.Model));
    }

    [Fact]
    public void FilterAndOrderModels_MatchesModelAndProfileName()
    {
        var models = new[]
        {
            Choice("p1", "qwen2.5:1.5b", "Ollama lokalna"),
            Choice("p2", "gemma4:31b", "Ollama Cloud", cloud: true),
            Choice("p1", "deepseek-r1:8b", "Laptop LAN")
        };
        var favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { models[1].Key };

        Assert.Equal(new[] { "gemma4:31b" }, ModelPickerControl.FilterAndOrderModels(models, favorites, "cloud").Select(item => item.Model));
        Assert.Equal(new[] { "gemma4:31b" }, ModelPickerControl.FilterAndOrderModels(models, favorites, "GEMMA").Select(item => item.Model));
        Assert.Empty(ModelPickerControl.FilterAndOrderModels(models, favorites, "zzz"));
    }

    [Fact]
    public void SameModelOnTwoProfiles_HasDistinctKeys()
    {
        var local = Choice("11111111111111111111111111111111", "gemma4:31b", "Lokalna");
        var cloud = Choice("22222222222222222222222222222222", "gemma4:31b", "Ollama Cloud", cloud: true);
        Assert.NotEqual(local.Key, cloud.Key);
        Assert.Equal("gemma4:31b", local.Model);
        Assert.Equal("gemma4:31b", cloud.Model);
    }

    [Fact]
    public void ChatSession_LastModelAndProfile_RoundTripInJson()
    {
        var profileId = Guid.NewGuid();
        var session = new ChatSession { Title = "Test", LastModel = "qwen2.5:1.5b", LastProfileId = profileId };

        var json = JsonSerializer.Serialize(session);
        var loaded = JsonSerializer.Deserialize<ChatSession>(json);

        Assert.NotNull(loaded);
        Assert.Equal("qwen2.5:1.5b", loaded!.LastModel);
        Assert.Equal(profileId, loaded.LastProfileId);
    }

    [Fact]
    public void ProfileClone_PreservesCloudTypeEnabledFavorites()
    {
        var profile = new OllamaProfile
        {
            Name = "Ollama Cloud", IsCloud = true, Enabled = true, Scheme = "https", Host = "ollama.com", Port = 443,
            ApiKey = "secret", DefaultModel = "qwen2.5:1.5b", FavoriteModels = ["qwen2.5:1.5b"]
        };

        var clone = profile.Clone();

        Assert.True(clone.IsCloud);
        Assert.True(clone.IsEnabled);
        Assert.Equal("secret", clone.ApiKey);
        Assert.Equal("qwen2.5:1.5b", clone.DefaultModel);
        Assert.Equal(["qwen2.5:1.5b"], clone.FavoriteModels);
        clone.FavoriteModels.Add("other");
        Assert.Single(profile.FavoriteModels);
    }

    [Fact]
    public void ResolveModelOptions_UsesProfileSpecificOverride()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var settings = new AppSettings
        {
            GenerationDefaults = new GenerationOptions { NumCtx = 8192, Temperature = 0.7 }
        };
        settings.ModelOverrides[settings.ModelOverrideKey(first, "gemma4:31b")] = new GenerationOptions { Temperature = 0.2 };

        var firstOptions = settings.ResolveModelOptions(first, "gemma4:31b");
        var secondOptions = settings.ResolveModelOptions(second, "gemma4:31b");

        Assert.Equal(8192, firstOptions.NumCtx);
        Assert.Equal(0.2, firstOptions.Temperature);
        Assert.Equal(0.7, secondOptions.Temperature);
    }

    [Fact]
    public void ChatSession_RagAttachments_RoundTripInJson()
    {
        var session = new ChatSession
        {
            RagAttachments =
            [
                new SelectedAttachment("/tmp/raport.pdf", "raport.pdf", false, true),
                new SelectedAttachment("/tmp/notatki.txt", "notatki.txt", false, false)
            ]
        };

        var loaded = JsonSerializer.Deserialize<ChatSession>(JsonSerializer.Serialize(session));

        Assert.NotNull(loaded);
        Assert.Equal(2, loaded!.RagAttachments.Count);
        Assert.Equal("/tmp/raport.pdf", loaded.RagAttachments[0].Path);
        Assert.True(loaded.RagAttachments[0].IsPdf);
        Assert.Equal("notatki.txt", loaded.RagAttachments[1].Name);
    }

    [Fact]
    public void OpenFolder_MissingDirectory_Throws()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            PlatformServices.OpenFolder("/tmp/opencode/definitely-missing-promptlama-folder"));
    }
}
