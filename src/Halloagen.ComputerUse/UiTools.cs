using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Windows;
using System.Linq;

namespace Halloagen.ComputerUse;

public sealed class UiInspectTool : ToolBase
{
    public override string Name => "ui.inspect";
    public override PermissionCategory Category => PermissionCategory.Screen;
    public override string Description =>
        "Inspects the accessibility tree of a window and returns its interactive elements (name, automation id, control type, value, position). This is the preferred way to find controls; it works without vision and without guessing coordinates. windowTitle is optional; the focused window is inspected by default.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", false, "Optional title (or part of it) of the window to inspect. Defaults to the focused window."));

    private readonly WindowService _windows;
    private readonly UiAutomationService _automation;
    public UiInspectTool(WindowService windows, UiAutomationService automation)
    {
        _windows = windows;
        _automation = automation;
    }

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var hwnd = ResolveHwnd(args, _windows, out var windowTitle);
        if (hwnd == IntPtr.Zero)
            return Task.FromResult(ToolResult.Fail(windowTitle is null
                ? "No focused window could be resolved."
                : $"No window with a title containing '{windowTitle}' is open."));

        var elements = _automation.InspectWindow(hwnd);
        var json = new JsonArray();
        foreach (var e in elements.Take(150))
            json.Add(new JsonObject
            {
                ["name"] = e.Name,
                ["automationId"] = e.AutomationId,
                ["type"] = e.ControlType,
                ["value"] = e.Value,
                ["rect"] = $"{e.X},{e.Y} {e.Width}x{e.Height}",
                ["depth"] = e.Depth,
            });
        return Task.FromResult(ToolResult.OkJson(new JsonObject
        {
            ["window"] = windowTitle ?? "(focused window)",
            ["returned"] = Math.Min(elements.Count, 150),
            ["total"] = elements.Count,
            ["elements"] = json,
            ["hint"] = "Use ui.click with the automationId or the exact element name, or ui.set_text to fill an edit field.",
        }.ToJsonString()));
    }

    internal static IntPtr ResolveHwnd(JsonElement args, WindowService windows, out string? matchedTitle)
    {
        var title = ArgString(args, "windowTitle");
        if (string.IsNullOrWhiteSpace(title))
        {
            var focused = windows.GetForegroundWindow();
            matchedTitle = focused?.Title;
            return focused?.Handle ?? IntPtr.Zero;
        }
        var target = windows.FindWindow(title);
        matchedTitle = target?.Title;
        return target?.Handle ?? IntPtr.Zero;
    }
}

public sealed class UiClickTool : ToolBase
{
    public override string Name => "ui.click";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Clicks a control inside a window through Windows UI Automation, located by automationId (preferred) or by its visible name. Safer than coordinate clicks. windowTitle is optional (focused window by default).";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", false, "Optional window title (or part of it). Defaults to the focused window."),
        new SchemaProp("automationId", "string", false, "The automation id of the control, as reported by ui.inspect. Preferred."),
        new SchemaProp("name", "string", false, "Part of the control's visible name, e.g. 'Save', 'OK', 'Login'."));

    private readonly WindowService _windows;
    private readonly UiAutomationService _automation;
    public UiClickTool(WindowService windows, UiAutomationService automation)
    {
        _windows = windows;
        _automation = automation;
    }

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var automationId = ArgString(args, "automationId");
        var name = ArgString(args, "name");
        if (string.IsNullOrEmpty(automationId) && string.IsNullOrEmpty(name))
            return Task.FromResult(ToolResult.Fail("Provide automationId or name of the control to click."));

        var hwnd = UiInspectTool.ResolveHwnd(args, _windows, out var title);
        if (hwnd == IntPtr.Zero)
            return Task.FromResult(ToolResult.Fail(title is null ? "No focused window could be resolved." : $"No window titled '{title}' is open."));

        var ok = _automation.TryClick(hwnd, string.IsNullOrEmpty(automationId) ? null : automationId, string.IsNullOrEmpty(name) ? null : name);
        return Task.FromResult(ok
            ? ToolResult.OkText($"Clicked the control in '{title}' (automationId='{automationId}', name='{name}').")
            : ToolResult.Fail($"No matching control was found in '{title}'. Run ui.inspect to see the available elements."));
    }
}

public sealed class UiSetTextTool : ToolBase
{
    public override string Name => "ui.set_text";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Clears an editable field (located by automationId or visible name) and enters new text, through UI Automation. Use it to fill text boxes; combine with ui.click for buttons.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", false, "Optional window title (or part of it). Defaults to the focused window."),
        new SchemaProp("automationId", "string", false, "Automation id of the edit field, as reported by ui.inspect. Preferred."),
        new SchemaProp("name", "string", false, "Part of the field's visible name or label."),
        new SchemaProp("value", "string", true, "The text to enter."));

    private readonly WindowService _windows;
    private readonly UiAutomationService _automation;
    public UiSetTextTool(WindowService windows, UiAutomationService automation)
    {
        _windows = windows;
        _automation = automation;
    }

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var automationId = ArgString(args, "automationId");
        var name = ArgString(args, "name");
        var value = ArgString(args, "value");
        if (string.IsNullOrEmpty(automationId) && string.IsNullOrEmpty(name))
            return Task.FromResult(ToolResult.Fail("Provide automationId or name of the field."));

        var hwnd = UiInspectTool.ResolveHwnd(args, _windows, out var title);
        if (hwnd == IntPtr.Zero)
            return Task.FromResult(ToolResult.Fail(title is null ? "No focused window could be resolved." : $"No window titled '{title}' is open."));

        var ok = _automation.TrySetText(hwnd, string.IsNullOrEmpty(automationId) ? null : automationId, string.IsNullOrEmpty(name) ? null : name, value);
        return Task.FromResult(ok
            ? ToolResult.OkText($"Set the text of the field in '{title}' to: {Truncate(value, 120)}")
            : ToolResult.Fail($"No editable field matched in '{title}'. Run ui.inspect to see the available elements."));
    }
}

public sealed class UiReadTextTool : ToolBase
{
    public override string Name => "ui.read_text";
    public override PermissionCategory Category => PermissionCategory.Screen;
    public override string Description =>
        "Reads all accessible text of a window (labels, fields, menus, document text) through UI Automation. Faster and more precise than a screenshot for reading content. windowTitle is optional (focused window by default).";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", false, "Optional window title (or part of it). Defaults to the focused window."));

    private readonly WindowService _windows;
    private readonly UiAutomationService _automation;
    public UiReadTextTool(WindowService windows, UiAutomationService automation)
    {
        _windows = windows;
        _automation = automation;
    }

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var hwnd = UiInspectTool.ResolveHwnd(args, _windows, out var title);
        if (hwnd == IntPtr.Zero)
            return Task.FromResult(ToolResult.Fail(title is null ? "No focused window could be resolved." : $"No window titled '{title}' is open."));

        var text = _automation.ReadWindowText(hwnd);
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(ToolResult.OkText($"The window '{title}' exposes no readable text. Use screen.capture_window plus the vision model instead."));
        return Task.FromResult(ToolResult.OkText(Truncate(text, 12000)));
    }
}
