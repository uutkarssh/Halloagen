using Halloagen.Core;
namespace Halloagen.AI;

/// <summary>A tool exposed to the model. The JSON schema follows JSON Schema draft-style used by OpenAI.</summary>
public sealed class ToolDefinition
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    /// <summary>JSON schema string for the tool's parameters object.</summary>
    public required string ParametersJsonSchema { get; init; }
}

/// <summary>A chat request in the provider-neutral format.</summary>
public sealed class ChatRequest
{
    public required string Model { get; init; }
    public string? SystemPrompt { get; init; }
    public required IReadOnlyList<Core.ChatMessage> Messages { get; init; }
    public IReadOnlyList<ToolDefinition>? Tools { get; init; }
    public bool Stream { get; init; }
    public double Temperature { get; init; } = 0.2;
    public int? MaxTokens { get; init; }
}

/// <summary>The aggregated response of a chat call. Tool calls are kept as raw JSON pending validation.</summary>
public sealed class ChatResponse
{
    public string Text { get; init; } = string.Empty;
    public IReadOnlyList<Core.ToolCallRequest>? ToolCalls { get; init; }
    public Core.UsageInfo? Usage { get; init; }
    /// <summary>Provider stop reason, normalized: "stop" | "tool_use" | "max_tokens" | other.</summary>
    public string? FinishReason { get; init; }
    public bool HasToolCalls => ToolCalls is { Count: > 0 };
}

public sealed record ConnectionTestResult(bool Ok, string Message, long LatencyMs, IReadOnlyList<string> SampleModels)
{
    public static ConnectionTestResult Success(string message, long latencyMs, IReadOnlyList<string> models) =>
        new(true, message, latencyMs, models);
    public static ConnectionTestResult Fail(string message, long latencyMs) =>
        new(false, message, latencyMs, Array.Empty<string>());
}

/// <summary>Receives streaming text deltas while a chat response is being produced.</summary>
public interface IStreamObserver
{
    void OnTextDelta(string delta);
}

public sealed class NullStreamObserver : IStreamObserver
{
    public static readonly NullStreamObserver Instance = new();
    public void OnTextDelta(string delta) { }
}

public sealed class StringBuilderObserver : IStreamObserver
{
    private readonly System.Text.StringBuilder _sb = new();
    public string Text => _sb.ToString();
    public void OnTextDelta(string delta) => _sb.Append(delta);
}
