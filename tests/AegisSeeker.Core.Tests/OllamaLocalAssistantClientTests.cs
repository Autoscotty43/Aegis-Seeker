using System.Net;
using System.Text;
using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class OllamaLocalAssistantClientTests
{
    [Fact]
    public async Task AskAsync_SendsGroundedContextOnlyToLoopbackAndReturnsLocalReply()
    {
        var requests = new List<(string Method, string Uri, string Body)>();
        using var client = new OllamaLocalAssistantClient(new StubHttpMessageHandler(async (request, token) =>
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(token);
            requests.Add((request.Method.Method, request.RequestUri!.ToString(), body));

            var json = request.Method == HttpMethod.Get
                ? """{"models":[{"name":"llama3.2:latest"}]}"""
                : """{"message":{"content":"CPU use is elevated in this snapshot."}}""";
            return JsonResponse(HttpStatusCode.OK, json);
        }));
        var snapshot = new PerformanceSnapshot(
            DateTimeOffset.UtcNow,
            90,
            900,
            1000,
            "C:\\",
            500,
            1000);
        var timeline = new[]
        {
            new TimelineEvent(
                1,
                DateTimeOffset.UtcNow,
                "Changed",
                "Game Launcher",
                "HKCU\\Run",
                "Command changed from launcher.exe to new-agent.exe.")
        };

        var reply = await client.AskAsync(
            "llama3.2",
            "Could high CPU contribute to a slowdown?",
            snapshot,
            timeline,
            [new LocalAssistantTurn("user", "What did the last scan notice?")]);

        Assert.True(reply.Succeeded);
        Assert.Contains("CPU use is elevated", reply.Answer);
        Assert.Equal(2, requests.Count);
        Assert.All(requests, request => Assert.Equal("127.0.0.1", new Uri(request.Uri).Host));
        Assert.Equal("http://127.0.0.1:11434/api/tags", requests[0].Uri);
        Assert.Equal("http://127.0.0.1:11434/api/chat", requests[1].Uri);
        Assert.Contains("90%", requests[1].Body);
        Assert.Contains("new-agent.exe", requests[1].Body);
        Assert.Contains("What did the last scan notice?", requests[1].Body);
        Assert.Contains("Never call a process", requests[1].Body);
        Assert.DoesNotContain("https://", requests[1].Body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_ReportsHowToInstallAMissingLocalModel()
    {
        var requestCount = 0;
        using var client = new OllamaLocalAssistantClient(new StubHttpMessageHandler((request, _) =>
        {
            requestCount++;
            return Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"models":[{"name":"other-model:latest"}]}"""));
        }));

        var availability = await client.CheckAvailabilityAsync("qwen2.5:3b");

        Assert.Equal(LocalAssistantAvailabilityState.ModelNotInstalled, availability.State);
        Assert.Contains("ollama pull qwen2.5:3b", availability.Message);
        Assert.Equal(1, requestCount);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_ExplainsWhenOllamaIsNotRunning()
    {
        using var client = new OllamaLocalAssistantClient(new StubHttpMessageHandler(
            (_, _) => throw new HttpRequestException("Connection refused.")));

        var availability = await client.CheckAvailabilityAsync("llama3.2");

        Assert.Equal(LocalAssistantAvailabilityState.RuntimeUnavailable, availability.State);
        Assert.Contains("127.0.0.1:11434", availability.Message);
        Assert.Contains("Start Ollama", availability.Message);
    }

    [Fact]
    public async Task AskAsync_DoesNotSendAChatRequestWhenModelIsNotInstalled()
    {
        var requestCount = 0;
        using var client = new OllamaLocalAssistantClient(new StubHttpMessageHandler((_, _) =>
        {
            requestCount++;
            return Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"models":[]}"""));
        }));

        var reply = await client.AskAsync(
            "llama3.2",
            "Why is my PC slow?",
            null,
            Array.Empty<TimelineEvent>());

        Assert.False(reply.Succeeded);
        Assert.Contains("not installed", reply.Message);
        Assert.Null(reply.Answer);
        Assert.Equal(1, requestCount);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_RejectsInvalidModelNamesBeforeMakingARequest()
    {
        var requestCount = 0;
        using var client = new OllamaLocalAssistantClient(new StubHttpMessageHandler((_, _) =>
        {
            requestCount++;
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"models":[]}"""));
        }));

        await Assert.ThrowsAsync<ArgumentException>(() => client.CheckAvailabilityAsync("model name"));

        Assert.Equal(0, requestCount);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            responseFactory(request, cancellationToken);
    }
}
