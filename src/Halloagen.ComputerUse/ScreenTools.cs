using System.Text.Json;
using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Windows;

namespace Halloagen.ComputerUse;

/// <summary>Captures the whole primary screen on demand. Screenshots only exist when a tool asks for one.</summary>
public sealed class ScreenCaptureTool : ToolBase
{
    public override string Name => "screen.capture";
    public override PermissionCategory Category => PermissionCategory.Screen;
    public override ToolRisk Risk => ToolRisk.Low;
    public override string Description =>
        "Captures a screenshot of the entire primary screen and attaches it to the conversation so you can see what the user sees. Use it before interacting with anything visual. Nothing is captured continuously.";
    public override string ParametersJsonSchema => Schema.Object();

    private readonly ScreenCaptureService _capture;
    public ScreenCaptureTool(ScreenCaptureService capture) => _capture = capture;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var image = _capture.CapturePrimaryScreen(
            ctx.Settings.ScreenshotMaxWidth, ctx.Settings.ScreenshotFormat, ctx.Settings.ScreenshotJpegQuality);
        if (image is null)
            return Task.FromResult(ToolResult.Fail("Screen capture failed. No monitor is attached or the desktop is not accessible."));
        return Task.FromResult(ToolResult.OkText(
            $"Captured the primary screen ({image.Width}x{image.Height}, {Format.Bytes(image.SizeBytes)}). The image is attached above.",
            new List<ImageAttachment> { image.ToAttachment() }));
    }
}

/// <summary>Captures one window (matched by title) instead of the whole screen.</summary>
public sealed class ScreenCaptureWindowTool : ToolBase
{
    public override string Name => "screen.capture_window";
    public override PermissionCategory Category => PermissionCategory.Screen;
    public override ToolRisk Risk => ToolRisk.Low;
    public override string Description =>
        "Captures a screenshot of a single window, found by (part of) its title, and attaches it to the conversation. Less data than a full-screen capture.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", true, "Title or part of the title of the window to capture (e.g. 'Notepad', 'Chrome')."));

    private readonly ScreenCaptureService _capture;
    private readonly WindowService _windows;
    public ScreenCaptureWindowTool(ScreenCaptureService capture, WindowService windows)
    {
        _capture = capture;
        _windows = windows;
    }

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var title = ArgString(args, "windowTitle");
        var target = _windows.FindWindow(title);
        if (target is null)
            return Task.FromResult(ToolResult.Fail($"No window with a title containing '{title}' is open."));
        var image = _capture.CaptureWindow(target.Handle, ctx.Settings.ScreenshotMaxWidth, ctx.Settings.ScreenshotFormat, ctx.Settings.ScreenshotJpegQuality);
        if (image is null)
            return Task.FromResult(ToolResult.Fail($"Could not capture '{target.Title}' (the window may be minimized)."));
        return Task.FromResult(ToolResult.OkText(
            $"Captured window '{target.Title}' ({image.Width}x{image.Height}). The image is attached above.",
            new List<ImageAttachment> { image.ToAttachment() }));
    }
}

/// <summary>Captures the screen and has the configured vision model describe it in text.</summary>
public sealed class ScreenDescribeTool : ToolBase
{
    public override string Name => "screen.describe";
    public override PermissionCategory Category => PermissionCategory.Screen;
    public override ToolRisk Risk => ToolRisk.Low;
    public override string Description =>
        "Captures the primary screen and returns a text description from the configured vision model: what apps are open, the active window, visible text and clickable elements. Use this when you do not need the raw image or when no vision model is set (this tool tells you if vision is unavailable).";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("question", "string", false, "Optional focus for the description, e.g. 'what dialog is open?'"));

    private readonly ScreenCaptureService _capture;
    private readonly IVisionBridge _vision;
    public ScreenDescribeTool(ScreenCaptureService capture, IVisionBridge vision)
    {
        _capture = capture;
        _vision = vision;
    }

    public override async Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var image = _capture.CapturePrimaryScreen(ctx.Settings.ScreenshotMaxWidth, ctx.Settings.ScreenshotFormat, ctx.Settings.ScreenshotJpegQuality);
        if (image is null)
            return ToolResult.Fail("Screen capture failed. No monitor is attached or the desktop is not accessible.");

        var question = ArgString(args, "question");
        var prompt = string.IsNullOrWhiteSpace(question)
            ? "Describe what is on this Windows screen: the open apps, the focused window, any dialogs, and the main visible text. Be concise and specific."
            : $"Look at this Windows screen and answer: {question}";
        var description = await _vision.DescribeWithPromptAsync(image.ToAttachment(), prompt, ctx.CancellationToken);
        if (!description.Ok)
            return ToolResult.Fail(description.Error?.Message ?? "Vision is not available.");
        return ToolResult.OkText(description.Value ?? "");
    }
}
