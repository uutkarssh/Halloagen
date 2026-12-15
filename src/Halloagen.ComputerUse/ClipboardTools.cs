using System.Text.Json;
using System.Windows;
using Halloagen.Agent;
using Halloagen.Core;

namespace Halloagen.ComputerUse;

/// <summary>Clipboard access runs on a dedicated STA thread: the agent engine is MTA.</summary>
internal static class ClipboardHelper
{
    public static bool SetText(string text)
    {
        var result = false;
        var thread = new Thread(() =>
        {
            try { Clipboard.SetText(text); result = true; }
            catch { result = false; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join(2000);
        return result;
    }

    public static string? GetText()
    {
        string? value = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (Clipboard.ContainsText()) value = Clipboard.GetText();
            }
            catch { value = null; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join(2000);
        return value;
    }
}

public sealed class ClipboardSetTool : ToolBase
{
    public override string Name => "clipboard.set";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Puts text on the Windows clipboard, replacing whatever is there. Use it to stage text for a paste (keyboard.press ctrl+v).";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("text", "string", true, "The text to place on the clipboard."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var text = ArgString(args, "text");
        if (string.IsNullOrEmpty(text))
            return Task.FromResult(ToolResult.Fail("'text' must not be empty."));
        return Task.FromResult(ClipboardHelper.SetText(text)
            ? ToolResult.OkText($"Placed {text.Length} characters on the clipboard. Use keyboard.press \"ctrl+v\" to paste it.")
            : ToolResult.Fail("Windows did not accept the clipboard write (another app may hold the clipboard)."));
    }
}

public sealed class ClipboardGetTool : ToolBase
{
    public override string Name => "clipboard.get";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Reads the current text on the Windows clipboard (only if it holds text). Use it when the user says they copied something for you.";
    public override string ParametersJsonSchema => Schema.Object();

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var text = ClipboardHelper.GetText();
        if (text is null)
            return Task.FromResult(ToolResult.OkText("The clipboard is empty or does not contain text."));
        return Task.FromResult(ToolResult.OkText(Truncate(text, 8000)));
    }
}
