using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Windows;
using System.Linq;

namespace Halloagen.ComputerUse;

public sealed class AppsListTool : ToolBase
{
    public override string Name => "apps.list";
    public override PermissionCategory Category => PermissionCategory.Applications;
    public override string Description =>
        "Lists installed applications by their Start Menu names, e.g. 'Notepad', 'Google Chrome', 'LibreOffice'. Use the exact shown name with apps.launch.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("filter", "string", false, "Optional case-insensitive fragment to filter app names."));

    private readonly ProcessService _processes;
    public AppsListTool(ProcessService processes) => _processes = processes;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var filter = ArgString(args, "filter");
        var apps = _processes.ListStartMenuApps();
        var filtered = string.IsNullOrEmpty(filter)
            ? apps
            : apps.Where(a => a.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult(ToolResult.OkJson(new JsonObject
        {
            ["count"] = filtered.Count,
            ["apps"] = new JsonArray(filtered.Select(a => JsonValue.Create(a.Name)).ToArray()),
        }.ToJsonString()));
    }
}

public sealed class AppsLaunchTool : ToolBase
{
    public override string Name => "apps.launch";
    public override PermissionCategory Category => PermissionCategory.Applications;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Launches an installed application by its Start Menu name (e.g. \"Notepad\", \"Google Chrome\"), opens a known folder (\"downloads\", \"documents\") or an existing folder path. Direct execution of .exe or script files is refused by design.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("name", "string", true, "App name from apps.list, a known folder name, or an existing folder path."));

    private readonly ProcessService _processes;
    public AppsLaunchTool(ProcessService processes) => _processes = processes;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var name = ArgString(args, "name");
        if (string.IsNullOrWhiteSpace(name))
            return Task.FromResult(ToolResult.Fail("'name' must not be empty."));

        var trimmed = name.Trim().Trim('"');
        if (Directory.Exists(trimmed))
        {
            var folder = _processes.OpenFolder(trimmed);
            return Task.FromResult(folder.Ok
                ? ToolResult.OkText($"Opened the folder '{trimmed}' in File Explorer.")
                : ToolResult.Fail(folder.Error?.Message ?? "Could not open the folder."));
        }

        if (trimmed.ToLowerInvariant() is "downloads" or "documents" or "desktop" or "pictures" or "music" or "videos")
        {
            var known = _processes.OpenKnownFolder(trimmed);
            return Task.FromResult(known.Ok
                ? ToolResult.OkText($"Opened the {trimmed} folder in File Explorer.")
                : ToolResult.Fail(known.Error?.Message ?? "Could not open the folder."));
        }

        var launch = _processes.LaunchApp(trimmed);
        return Task.FromResult(launch.Ok
            ? ToolResult.OkText($"Launched '{trimmed}'. Give it a moment, then use windows.list or ui.inspect to interact.")
            : ToolResult.Fail(launch.Error?.Message ?? "Could not launch the app."));
    }
}

public sealed class BrowserOpenTool : ToolBase
{
    public override string Name => "browser.open";
    public override PermissionCategory Category => PermissionCategory.Browser;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Opens a website (http/https only) in the user's default browser in a new tab. After it loads, use windows.list, ui.inspect and ui.read_text on the browser window to read or interact with the page. Filling sensitive forms or submitting purchases must be confirmed by the user first.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("url", "string", true, "Full URL, must start with http:// or https://."));

    private readonly ProcessService _processes;
    public BrowserOpenTool(ProcessService processes) => _processes = processes;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var url = ArgString(args, "url").Trim();
        if (string.IsNullOrWhiteSpace(url))
            return Task.FromResult(ToolResult.Fail("'url' must not be empty."));
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            url = "https://" + url;

        var open = _processes.OpenUrl(url);
        return Task.FromResult(open.Ok
            ? ToolResult.OkText($"Opened '{url}' in the default browser. Wait a few seconds for the page to load, then ui.inspect the browser window to see its content.")
            : ToolResult.Fail(open.Error?.Message ?? "Could not open the URL."));
    }
}
