using System.Net;
using System.Net.Sockets;
using System.Text;
using PromptLama;
using Xunit;

namespace PromptLama.Tests;

public class OllamaCloudAuthTests
{
    [Fact]
    public async Task GetModelsAsync_SendsBearerTokenWhenApiKeySet()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        using var http = new HttpListener();
        http.Prefixes.Add($"http://127.0.0.1:{port}/");
        http.Start();
        var captured = new TaskCompletionSource<string?>();
        var server = Task.Run(async () =>
        {
            var context = await http.GetContextAsync();
            captured.TrySetResult(context.Request.Headers["Authorization"]);
            var bytes = Encoding.UTF8.GetBytes("{\"models\":[{\"name\":\"gemma4:31b\",\"capabilities\":[\"completion\",\"tools\"]}]}");
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        });

        try
        {
            using var client = new HttpClient();
            var ollama = new OllamaClient(client) { ApiKey = "test-cloud-key" };
            var models = await ollama.GetModelsAsync(new Uri($"http://127.0.0.1:{port}"));
            await server;
            Assert.Equal("Bearer test-cloud-key", await captured.Task);
            Assert.Single(models);
            Assert.Equal("gemma4:31b", models[0].Name);
        }
        finally
        {
            http.Stop();
        }
    }
}
