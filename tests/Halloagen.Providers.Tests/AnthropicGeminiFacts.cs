using Halloagen.AI;
using System.Net;
using System.Text;
using Halloagen.Core;
using Halloagen.Providers;
using Halloagen.Security;
using Xunit;
using static Halloagen.Providers.Tests.OpenAiProviderTests;

namespace Halloagen.Providers.Tests;

public class AnthropicProviderTests
{
    private static (AnthropicProvider Provider, FakeHandler Handler) Create()
    {
        var handler = new FakeHandler();
        var secrets = new InMemorySecretStore();
        secrets.Save("slot", "test-key");
        var config = new ProviderConfig
        {
            Id = "p1",
            TemplateId = "anthropic",
            DisplayName = "Test Anthropic",
            Kind = ProviderKind.Anthropic,
            BaseUrl = "https://api.test",
            ApiKeySlot = "slot",
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
        return (new AnthropicProvider(config, secrets, new HttpClient(handler)), handler);
    }

    [Fact]
    public async Task RequestBodyUsesAnthropicShape()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.OK,
            "{\"content\":[{\"type\":\"text\",\"text\":\"done\"}],\"usage\":{\"input_tokens\":3,\"output_tokens\":2},\"stop_reason\":\"end_turn\"}");

        var request = new ChatRequest
        {
            Model = "claude-x",
            SystemPrompt = "sys",
            Messages = new List<ChatMessage>
            {
                ChatMessage.User("hello", new List<ImageAttachment> { new() { MediaType = "image/png", Data = new byte[] { 1, 2, 3 }, Width = 640, Height = 480 } }),
            },
            Tools = new[] { new ToolDefinition { Name = "files.search", Description = "d", ParametersJsonSchema = "{\"type\":\"object\"}" } },
        };

        var response = await provider.SendChatAsync(request, null, CancellationToken.None);

        var body = handler.LastRequestBody();
        Assert.Contains("\"system\":\"sys\"", body);
        Assert.Contains("\"media_type\":\"image/png\"", body);
        Assert.Contains("\"input_schema\"", body);
        Assert.Contains("\"max_tokens\"", body);
        Assert.Contains("x-api-key", handler.Requests[0].Headers.ToString(), StringComparison.OrdinalIgnoreCase);

        Assert.Equal("done", response.Text);
        Assert.Equal(5, response.Usage!.TotalTokens);
    }

    [Fact]
    public async Task ConsecutiveToolResultsMergeIntoOneUserMessage()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.OK, "{\"content\":[]}");

        var messages = new List<ChatMessage>
        {
            ChatMessage.User("go"),
            ChatMessage.Assistant("working", new List<ToolCallRequest>
            {
                new() { Id = "t1", Name = "files.search", ArgumentsJson = "{}" },
                new() { Id = "t2", Name = "files.read", ArgumentsJson = "{}" },
            }),
            ChatMessage.Tool("t1", "files.search", "result-1"),
            ChatMessage.Tool("t2", "files.read", "result-2"),
            ChatMessage.User("[image]", new List<ImageAttachment> { new() { MediaType = "image/png", Data = new byte[] { 1 }, Width = 1, Height = 1 } }),
        };

        await provider.SendChatAsync(new ChatRequest { Model = "claude-x", Messages = messages }, null, CancellationToken.None);

        var body = handler.LastRequestBody();
        // one user message carries both tool_result blocks plus the image, so roles alternate correctly
        Assert.Contains("\"tool_use_id\":\"t1\"", body);
        Assert.Contains("\"tool_use_id\":\"t2\"", body);
        var roleCount = body.Split("\"role\":").Length - 1;
        Assert.Equal(3, roleCount); // user("go"), assistant(tool_use), merged user (tool_results + image)
    }

    [Fact]
    public async Task ParsesToolUseBlocks()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.OK,
            "{\"content\":[{\"type\":\"text\",\"text\":\"thinking\"},{\"type\":\"tool_use\",\"id\":\"toolu-1\",\"name\":\"files.search\",\"input\":{\"root\":\"downloads\"}}],\"stop_reason\":\"tool_use\"}");

        var response = await provider.SendChatAsync(new ChatRequest { Model = "claude-x", Messages = new List<ChatMessage> { ChatMessage.User("go") } }, null, CancellationToken.None);
        var call = Assert.Single(response.ToolCalls!);
        Assert.Equal("toolu-1", call.Id);
        Assert.Equal("files.search", call.Name);
        Assert.Equal("{\"root\":\"downloads\"}", call.ArgumentsJson);
    }

    [Fact]
    public async Task StreamsTextAndToolInputJson()
    {
        var (provider, handler) = Create();
        var sse = string.Join("\n",
            "event: message_start",
            "data: {\"type\":\"message_start\",\"message\":{\"usage\":{\"input_tokens\":7}}}",
            "",
            "event: content_block_start",
            "data: {\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"tool_use\",\"id\":\"toolu-2\",\"name\":\"ui.click\"}}",
            "",
            "event: content_block_delta",
            "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"input_json_delta\",\"partial_json\":\"{\\\"na\"}}",
            "",
            "event: content_block_delta",
            "data: {\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"input_json_delta\",\"partial_json\":\"me\\\":\\\"ok\\\"}\"}}",
            "",
            "event: content_block_delta",
            "data: {\"type\":\"content_block_delta\",\"index\":1,\"delta\":{\"type\":\"text_delta\",\"text\":\"Hi\"}}",
            "",
            "event: message_delta",
            "data: {\"type\":\"message_delta\",\"delta\":{\"stop_reason\":\"tool_use\"},\"usage\":{\"output_tokens\":4}}",
            "",
            "event: message_stop",
            "data: {\"type\":\"message_stop\"}",
            "",
            "");
        handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sse, Encoding.UTF8, "text/event-stream")
        };

        var response = await provider.SendChatAsync(
            new ChatRequest { Model = "claude-x", Messages = new List<ChatMessage> { ChatMessage.User("go") }, Stream = true },
            NullStreamObserver.Instance, CancellationToken.None);

        var call = Assert.Single(response.ToolCalls!);
        Assert.Equal("ui.click", call.Name);
        Assert.Equal("{\"name\":\"ok\"}", call.ArgumentsJson);
        Assert.Equal("Hi", response.Text);
        Assert.Equal(11, response.Usage!.TotalTokens);
    }

    [Fact]
    public async Task Maps401ToAuthenticationError()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.Unauthorized, "{\"type\":\"error\",\"error\":{\"type\":\"authentication_error\",\"message\":\"key not valid\"}}");

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(
            new ChatRequest { Model = "claude-x", Messages = new List<ChatMessage> { ChatMessage.User("go") } }, null, CancellationToken.None));
        Assert.Equal(ProviderError.Authentication, ex.Kind);
        Assert.Contains("key not valid", ex.UserMessage);
    }
}

public class GeminiProviderTests
{
    private static (GeminiProvider Provider, FakeHandler Handler) Create()
    {
        var handler = new FakeHandler();
        var secrets = new InMemorySecretStore();
        secrets.Save("slot", "test-key");
        var config = new ProviderConfig
        {
            Id = "p1",
            TemplateId = "gemini",
            DisplayName = "Test Gemini",
            Kind = ProviderKind.Gemini,
            BaseUrl = "https://api.test",
            ApiKeySlot = "slot",
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
        return (new GeminiProvider(config, secrets, new HttpClient(handler)), handler);
    }

    [Fact]
    public async Task RequestBodyUsesGeminiShapeAndFunctionDeclarations()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.OK,
            "{\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":\"done\"}]},\"finishReason\":\"STOP\"}],\"usageMetadata\":{\"promptTokenCount\":11,\"candidatesTokenCount\":4}}");

        var request = new ChatRequest
        {
            Model = "gemini-x",
            SystemPrompt = "sys",
            Messages = new List<ChatMessage>
            {
                ChatMessage.User("look", new List<ImageAttachment> { new() { MediaType = "image/png", Data = new byte[] { 1, 2, 3 }, Width = 640, Height = 480 } }),
            },
            Tools = new[] { new ToolDefinition { Name = "files.search", Description = "d", ParametersJsonSchema = "{\"type\":\"object\"}" } },
        };

        var response = await provider.SendChatAsync(request, null, CancellationToken.None);

        var body = handler.LastRequestBody();
        Assert.Contains("\"systemInstruction\"", body);
        Assert.Contains("\"inline_data\"", body);
        Assert.Contains("\"functionDeclarations\"", body);
        Assert.Contains("\"files_search\"", body); // sanitized: no dots
        Assert.Contains("\"generationConfig\"", body);

        Assert.Equal("done", response.Text);
        Assert.Equal(15, response.Usage!.TotalTokens);
    }

    [Fact]
    public async Task ParsesFunctionCallsAndRestoresDottedNames()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.OK,
            "{\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"functionCall\":{\"name\":\"files_search\",\"args\":{\"root\":\"downloads\"}}}]}}]}");

        var request = new ChatRequest
        {
            Model = "gemini-x",
            Messages = new List<ChatMessage> { ChatMessage.User("go") },
            Tools = new[] { new ToolDefinition { Name = "files.search", Description = "d", ParametersJsonSchema = "{\"type\":\"object\"}" } },
        };
        var response = await provider.SendChatAsync(request, null, CancellationToken.None);

        var call = Assert.Single(response.ToolCalls!);
        Assert.Equal("files.search", call.Name);
        Assert.Equal("{\"root\":\"downloads\"}", call.ArgumentsJson);
    }

    [Fact]
    public async Task ToolResultsAreMappedToFunctionResponses()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.OK, "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"ok\"}]}}]}");

        var messages = new List<ChatMessage>
        {
            ChatMessage.User("go"),
            ChatMessage.Assistant("", new List<ToolCallRequest> { new() { Id = "f1", Name = "files.search", ArgumentsJson = "{}" } }),
            ChatMessage.Tool("f1", "files.search", "found 2 files"),
        };
        await provider.SendChatAsync(new ChatRequest { Model = "gemini-x", Messages = messages }, null, CancellationToken.None);

        var body = handler.LastRequestBody();
        Assert.Contains("\"functionResponse\"", body);
        Assert.Contains("\"files_search\"", body);
        Assert.Contains("found 2 files", body);
    }

    [Fact]
    public async Task StreamsSseChunks()
    {
        var (provider, handler) = Create();
        var sse = string.Join("\n",
            "data: {\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":\"He\"}]}}]}",
            "",
            "data: {\"candidates\":[{\"content\":{\"role\":\"model\",\"parts\":[{\"text\":\"y\"}]},\"finishReason\":\"STOP\"}],\"usageMetadata\":{\"promptTokenCount\":3,\"candidatesTokenCount\":2}}",
            "",
            "");
        handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sse, Encoding.UTF8, "text/event-stream")
        };

        var collector = new Halloagen.AI.StringBuilderObserver();
        var response = await provider.SendChatAsync(
            new ChatRequest { Model = "gemini-x", Messages = new List<ChatMessage> { ChatMessage.User("go") }, Stream = true },
            collector, CancellationToken.None);

        Assert.Equal("Hey", collector.Text);
        Assert.Equal("Hey", response.Text);
        Assert.Equal(5, response.Usage!.TotalTokens);
    }

    [Fact]
    public async Task Maps403ToAuthentication()
    {
        var (provider, handler) = Create();
        handler.Responder = _ => Json(HttpStatusCode.Forbidden, "{\"error\":{\"message\":\"API key not valid\"}}");

        var ex = await Assert.ThrowsAsync<ProviderException>(() => provider.SendChatAsync(
            new ChatRequest { Model = "gemini-x", Messages = new List<ChatMessage> { ChatMessage.User("go") } }, null, CancellationToken.None));
        Assert.Equal(ProviderError.Authentication, ex.Kind);
    }
}
