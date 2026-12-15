namespace Halloagen.Core;

/// <summary>An image attached to a chat message (for vision-capable models).</summary>
public sealed class ImageAttachment
{
    public required string MediaType { get; init; }   // "image/png" or "image/jpeg"
    public required byte[] Data { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
}

/// <summary>A tool invocation requested by the model. Arguments are kept as raw JSON and validated before execution.</summary>
public sealed class ToolCallRequest
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ArgumentsJson { get; init; }
}

/// <summary>Token usage reported by a provider when available.</summary>
public sealed class UsageInfo
{
    public long PromptTokens { get; init; }
    public long CompletionTokens { get; init; }
    public long TotalTokens => PromptTokens + CompletionTokens;
}

/// <summary>A provider-neutral chat message. Providers translate this to their wire format.</summary>
public sealed class ChatMessage
{
    public required ChatRole Role { get; init; }
    public string Text { get; init; } = string.Empty;
    public List<ImageAttachment>? Images { get; init; }

    /// <summary>Tool calls made by the assistant (Role == Assistant only).</summary>
    public IReadOnlyList<ToolCallRequest>? ToolCalls { get; init; }

    /// <summary>Correlation id when Role == Tool (the tool result message).</summary>
    public string? ToolCallId { get; init; }
    public string? ToolName { get; init; }

    public UsageInfo? Usage { get; init; }

    public static ChatMessage User(string text, List<ImageAttachment>? images = null) =>
        new() { Role = ChatRole.User, Text = text, Images = images };

    public static ChatMessage Assistant(string text, IReadOnlyList<ToolCallRequest>? toolCalls = null, UsageInfo? usage = null) =>
        new() { Role = ChatRole.Assistant, Text = text, ToolCalls = toolCalls, Usage = usage };

    public static ChatMessage Tool(string toolCallId, string toolName, string content) =>
        new() { Role = ChatRole.Tool, Text = content, ToolCallId = toolCallId, ToolName = toolName };

    public static ChatMessage System(string text) => new() { Role = ChatRole.System, Text = text };
}
