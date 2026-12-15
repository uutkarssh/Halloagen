using System.Text.Json;
using Halloagen.AI;
using Halloagen.Core;

namespace Halloagen.Agent;

/// <summary>Execution context handed to tools. The engine pre-validates permissions; tools run trusted.</summary>
public sealed class ToolContext
{
    public required CancellationToken CancellationToken { get; init; }
    public required ILogService Log { get; init; }
    public required AppSettings Settings { get; init; }
}

public sealed class ToolResult
{
    public bool Ok { get; init; }
    /// <summary>Text fed back to the model (or shown to the user on failure).</summary>
    public string Output { get; init; } = "";
    public string? Error { get; init; }
    /// <summary>Optional images that become part of the conversation (e.g. screenshots).</summary>
    public List<ImageAttachment>? Images { get; init; }

    public static ToolResult OkText(string output, List<ImageAttachment>? images = null) =>
        new() { Ok = true, Output = output, Images = images };

    public static ToolResult OkJson(string json) => new() { Ok = true, Output = json };
    public static ToolResult Fail(string error) => new() { Ok = false, Output = error, Error = error };
}

/// <summary>
/// A single computer-use capability. Implementations live in Halloagen.ComputerUse.
/// The engine — never the model — decides whether a call actually runs.
/// </summary>
public interface IAgentTool
{
    string Name { get; }
    string Description { get; }
    PermissionCategory Category { get; }
    ToolRisk Risk { get; }
    /// <summary>JSON schema of the arguments object the model must supply.</summary>
    string ParametersJsonSchema { get; }
    Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx);
}

/// <summary>
/// Bridge used by screen tools to interpret a captured screenshot with the configured vision model.
/// Implemented by the app layer, which resolves the vision provider from the Models configuration.
/// </summary>
public interface IVisionBridge
{
    Task<Result<string>> DescribeAsync(ImageAttachment image, CancellationToken ct);
    Task<Result<string>> DescribeWithPromptAsync(ImageAttachment image, string prompt, CancellationToken ct);
}

public sealed class UnavailableVisionBridge : IVisionBridge
{
    public static readonly UnavailableVisionBridge Instance = new();
    public Task<Result<string>> DescribeAsync(ImageAttachment image, CancellationToken ct) =>
        Task.FromResult(Result<string>.Failure("no-vision-model",
            "No vision model is configured. Assign one on the Models page to let the assistant understand the screen."));

    public Task<Result<string>> DescribeWithPromptAsync(ImageAttachment image, string prompt, CancellationToken ct) =>
        DescribeAsync(image, ct);
}
