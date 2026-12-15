using System.Net;
using System.Text;
using Halloagen.AI;
using Halloagen.Core;
using Halloagen.Providers;
using Halloagen.Security;
using Xunit;

namespace Halloagen.Providers.Tests;

internal sealed class FakeHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };

    public List<HttpRequestMessage> Requests { get; } = new();
    public List<string> RequestBodies { get; } = new();
    public List<string> RequestUrls { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        RequestUrls.Add(request.RequestUri!.ToString());
        RequestBodies.Add(request.Content?.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult() ?? "");
        return Task.FromResult(Responder(request));
    }

    public string LastRequestBody() => RequestBodies.Count == 0 ? "" : RequestBodies[^1];
    public string LastRequestUrl() => RequestUrls.Count == 0 ? "" : RequestUrls[^1];
}

public static class TestSetup
{
    internal static (OpenAiCompatibleProvider Provider, FakeHandler Handler) OpenAi(ISecretStore? secrets = null)
    {
        var handler = new FakeHandler();
        var store = secrets ?? new InMemorySecretStore();
        if (secrets is null)
            store.Save("slot", "test-key");
        var config = new ProviderConfig
        {
            Id = "p1",
            TemplateId = "openai",
            DisplayName = "Test OpenAI",
            Kind = ProviderKind.OpenAiCompatible,
            BaseUrl = "https://api.test/v1",
            ApiKeySlot = "slot",
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
        return (new OpenAiCompatibleProvider(config, store, new HttpClient(handler)), handler);
    }

    public static ChatRequest SampleRequest(bool withTools = true, bool withImage = false, bool stream = false) => new()
    {
        Model = "gpt-x",
        Stream = stream,
        SystemPrompt = "You are helpful.",
        Messages = new List<ChatMessage>
        {
            ChatMessage.User(withImage
                ? "What is on screen?"
                : "Open the downloads folder", withImage ? new List<ImageAttachment> { new() { MediaType = "image/png", Data = new byte[] { 1, 2, 3 }, Width = 640, Height = 480 } } : null),
        },
        Tools = withTools
            ? new[] { new ToolDefinition { Name = "files.search", Description = "search files", ParametersJsonSchema = "{\"type\":\"object\",\"properties\":{\"root\":{\"type\":\"string\"}},\"required\":[\"root\"]}" } }
            : null,
    };
}

public class SseParserTests
{
    private static List<SseEvent> Parse(string sse)
    {
        using var reader = new StringReader(sse);
        return SseParser.ReadEventsAsync(reader, CancellationToken.None).ToBlockingEnumerable().ToList();
    }

    [Fact]
    public void ParsesDataEventsAndNames()
    {
        var events = Parse("event: one\ndata: {\"a\":1}\n\ndata: second\n\n");
        Assert.Equal(2, events.Count);
        Assert.Equal("one", events[0].Name);
        Assert.Equal("{\"a\":1}", events[0].Data);
        Assert.Null(events[1].Name);
        Assert.Equal("second", events[1].Data);
    }

    [Fact]
    public void MultiDataLinesAreJoinedWithNewlines()
    {
        var events = Parse("data: line1\ndata: line2\n\n");
        Assert.Single(events);
        Assert.Equal("line1\nline2", events[0].Data);
    }

    [Fact]
    public void HandlesCrlfAndCommentsAndDone()
    {
        var events = Parse(": keep-alive\r\ndata: [DONE]\r\n\r\n");
        Assert.Single(events);
        Assert.Equal("[DONE]", events[0].Data);
    }

    [Fact]
    public void TrailingEventWithoutBlankLineIsEmitted()
    {
        var events = Parse("data: tail");
        Assert.Single(events);
        Assert.Equal("tail", events[0].Data);
    }
}

public class OpenAiProviderTests
{
    [Fact]
    public async Task ListModelsParsesDataArray()
    {
        var (provider, handler) = TestSetup.OpenAi();
        handler.Responder = _ => Json(HttpStatusCode.OK, "{\"data\":[{\"id\":\"gpt-4o\"},{\"id\":\"gpt-4o-mini\"}]}");

        var models = await provider.ListModelsAsync(CancellationToken.None);
        Assert.Equal(2, models.Count);
        Assert.Equal("gpt-4o", models[0].Id);
        Assert.Equal(handler.Requests[0].RequestUri!.ToString(), "https://api.test/v1/models");
    }

    [Fact]
    public async Task SendChatRequestShapeIsCorrect()
    {
        var (provider, handler) = TestSetup.OpenAi();
        handler.Responder = _ => Json(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"done\"},\"finish_reason\":\"stop\"}],\"usage\":{\"prompt_tokens\":10,\"completion_tokens\":5}}");

        var response = await provider.SendChatAsync(TestSetup.SampleRequest(withImage: true), null, CancellationToken.None);

        var body = handler.LastRequestBody();
        Assert.Contains("\"model\":\"gpt-x\"", body);
        Assert.Contains("\"role\":\"system\"", body);
        Assert.Contains("data:image/png;base64,", body);
        Assert.Contains("\"files.search\"", body);
        Assert.Contains("\"required\":[\"root\"]", body);

        Assert.Equal("done", response.Text);
        Assert.Equal(15, response.Usage!.TotalTokens);
        Assert.Null(response.ToolCalls);
    }

    [Fact]
    public async Task ParsesToolCallsWithJsonArguments()
    {
        var (provider, handler) = TestSetup.OpenAi();
        handler.Responder = _ => Json(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":null,\"tool_calls\":[{\"id\":\"call-1\",\"type\":\"function\",\"function\":{\"name\":\"files.search\",\"arguments\":\"{\\\"root\\\":\\\"downloads\\\"}\"}}]},\"finish_reason\":\"tool_calls\"}]}");

        var response = await provider.SendChatAsync(TestSetup.SampleRequest(), null, CancellationToken.None);
        var call = Assert.Single(response.ToolCalls!);
        Assert.Equal("call-1", call.Id);
        Assert.Equal("files.search", call.Name);
        Assert.Contains("downloads", call.ArgumentsJson);
    }

    [Fact]
    public async Task StreamsTextDeltasAndAssemblesToolCalls()
    {
        var (provider, handler) = TestSetup.OpenAi();
        var sse = string.Join("\n",
            "data: {\"choices\":[{\"delta\":{\"role\":\"assistant\"}}]}",
            "",
            "data: {\"choices\":[{\"delta\":{\"content\":\"Hel\"}}]}",
            "",
            "data: {\"choices\":[{\"delta\":{\"content\":\"lo\"}}]}",
            "",
            "data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":0,\"id\":\"call-9\",\"function\":{\"name\":\"files.search\",\"arguments\":\"{\\\"ro\"}}]}}]}",
            "",
            "data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":0,\"function\":{\"arguments\":\"ot\\\":\\\"downloads\\\"}\"}}]}}]}",
            "",
            "data: {\"choices\":[{\"finish_reason\":\"tool_calls\"}]}",
            "",
            "data: [DONE]",
            "",
            "");
        handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sse, Encoding.UTF8, "text/event-stream")
        };

        var collector = new StringBuilderObserver();
        var response = await provider.SendChatAsync(TestSetup.SampleRequest(stream: true), collector, CancellationToken.None);

        Assert.Equal("Hello", collector.Text);
        Assert.Equal("Hello", response.Text);
        var call = Assert.Single(response.ToolCalls!);
        Assert.Equal("call-9", call.Id);
        Assert.Equal("files.search", call.Name);
        Assert.Equal("{\"root\":\"downloads\"}", call.ArgumentsJson);
    }

    [Fact]
    public async Task MapsHttpErrorsToTypedExceptions()
    {
        var (provider, handler) = TestSetup.OpenAi();

        handler.Responder = _ => Json(HttpStatusCode.Unauthorized, "{\"error\":{\"message\":\"bad key\"}}");
        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(TestSetup.SampleRequest(), null, CancellationToken.None));
        Assert.Equal(ProviderError.Authentication, ex.Kind);

        handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
        ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(TestSetup.SampleRequest(), null, CancellationToken.None));
        Assert.Equal(ProviderError.RateLimited, ex.Kind);

        handler.Responder = _ => Json(HttpStatusCode.BadRequest, "{\"error\":{\"message\":\"maximum context length exceeded\"}}");
        ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(TestSetup.SampleRequest(), null, CancellationToken.None));
        Assert.Equal(ProviderError.ContextTooLong, ex.Kind);

        handler.Responder = _ => Json(HttpStatusCode.InternalServerError, "oops");
        ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(TestSetup.SampleRequest(), null, CancellationToken.None));
        Assert.Equal(ProviderError.Server, ex.Kind);
    }

    [Fact]
    public async Task MissingKeyFailsWithoutSendingAnything()
    {
        var secrets = new InMemorySecretStore(); // no key saved
        var (provider, handler) = TestSetup.OpenAi(secrets);

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(TestSetup.SampleRequest(), null, CancellationToken.None));
        Assert.Equal(ProviderError.MissingApiKey, ex.Kind);
        Assert.Empty(handler.Requests);
    }

    internal static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}

public class ProviderFactoryTests
{
    [Fact]
    public void MapsKindsToImplementations()
    {
        Assert.IsType<OpenAiCompatibleProvider>(ProviderFactory.Create(New(ProviderKind.OpenAiCompatible), new InMemorySecretStore()));
        Assert.IsType<AnthropicProvider>(ProviderFactory.Create(New(ProviderKind.Anthropic), new InMemorySecretStore()));
        Assert.IsType<GeminiProvider>(ProviderFactory.Create(New(ProviderKind.Gemini), new InMemorySecretStore()));
    }

    private static ProviderConfig New(ProviderKind kind) => new()
    {
        Id = "p1",
        TemplateId = "x",
        DisplayName = "x",
        Kind = kind,
        BaseUrl = "https://example",
        ApiKeySlot = "slot",
        CreatedUtc = DateTime.UtcNow,
        UpdatedUtc = DateTime.UtcNow,
    };
}
