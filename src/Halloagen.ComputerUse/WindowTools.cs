using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Windows;
using System.Linq;

namespace Halloagen.ComputerUse;

public sealed class WindowsListTool : ToolBase
{
    public override string Name => "windows.list";
    public override PermissionCategory Category => PermissionCategory.Screen;
    public override string Description =>
        "Lists the currently open top-level windows with title, process name and which one is focused. Use it before targeting a specific window.";
    public override string ParametersJsonSchema => Schema.Object();

    private readonly WindowService _windows;
    public WindowsListTool(WindowService windows) => _windows = windows;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var windows = _windows.ListWindows();
        if (windows.Count == 0)
            return Task.FromResult(ToolResult.OkText("No visible windows are open."));

        var json = new JsonArray();
        foreach (var w in windows.Take(40))
            json.Add(new JsonObject
            {
                ["title"] = w.Title,
                ["process"] = w.ProcessName,
                ["focused"] = w.IsFocused,
            });
        return Task.FromResult(ToolResult.OkJson(new JsonObject
        {
            ["count"] = windows.Count,
            ["windows"] = json,
        }.ToJsonString()));
    }
}

public sealed class WindowsFocusTool : ToolBase
{
    public override string Name => "windows.focus";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Brings a window (matched by part of its title) to the foreground. The window switch happens immediately; use windows.list first to pick the right title.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", true, "Title or part of the title of the window to focus."));

    private readonly WindowService _windows;
    public WindowsFocusTool(WindowService windows) => _windows = windows;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var title = ArgString(args, "windowTitle");
        var target = _windows.FindWindow(title);
        if (target is null)
            return Task.FromResult(ToolResult.Fail($"No window with a title containing '{title}' is open."));
        return Task.FromResult(_windows.FocusWindow(title)
            ? ToolResult.OkText($"Focused window '{target.Title}'.")
            : ToolResult.Fail($"Could not bring '{target.Title}' to the foreground (Windows refused the focus request)."));
    }
}

public sealed class WindowStateTool : ToolBase
{
    public override string Name => "windows.set_state";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Minimizes, maximizes or restores a window matched by part of its title. Harmless and reversible.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("windowTitle", "string", true, "Title or part of the title of the window."),
        new SchemaProp("state", "string", true, "One of: minimize, maximize, restore.", new[] { "minimize", "maximize", "restore" }));

    private readonly WindowService _windows;
    public WindowStateTool(WindowService windows) => _windows = windows;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var title = ArgString(args, "windowTitle");
        var state = ArgString(args, "state", "restore");
        var target = _windows.FindWindow(title);
        if (target is null)
            return Task.FromResult(ToolResult.Fail($"No window with a title containing '{title}' is open."));
        return Task.FromResult(_windows.SetWindowState(title, state)
            ? ToolResult.OkText($"Window '{target.Title}' is now {state}d.".Replace("restored", "restored"))
            : ToolResult.Fail($"Could not change the state of '{target.Title}'."));
    }
}
