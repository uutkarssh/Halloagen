using System.Text.Json;
using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Windows;

namespace Halloagen.ComputerUse;

public sealed class KeyboardTypeTool : ToolBase
{
    public override string Name => "keyboard.type";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Types literal text into the window that currently has keyboard focus (as if the user pressed the keys). Prefer ui.set_text for filling specific fields; use this only when a field cannot be located through UI Automation.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("text", "string", true, "The exact text to type. Newlines are supported."));

    private readonly InputSimulator _input;
    public KeyboardTypeTool(InputSimulator input) => _input = input;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var text = ArgString(args, "text");
        if (string.IsNullOrEmpty(text))
            return Task.FromResult(ToolResult.Fail("'text' must not be empty."));
        try
        {
            _input.TypeText(text);
            return Task.FromResult(ToolResult.OkText($"Typed {text.Length} characters into the focused window."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail("Could not type the text: " + ex.Message));
        }
    }
}

public sealed class KeyboardPressTool : ToolBase
{
    public override string Name => "keyboard.press";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Presses a key or hotkey combination in the focused window, e.g. \"enter\", \"ctrl+s\", \"alt+tab\", \"ctrl+shift+esc\". Use it for shortcuts; the key names are letters, digits, f1..f12, enter, esc, tab, space, arrows, home, end, pageup, pagedown, delete, backspace, printscreen.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("combo", "string", true, "Key combination with + as separator, e.g. \"ctrl+s\" or \"enter\"."));

    private readonly InputSimulator _input;
    public KeyboardPressTool(InputSimulator input) => _input = input;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var combo = ArgString(args, "combo");
        if (string.IsNullOrWhiteSpace(combo))
            return Task.FromResult(ToolResult.Fail("'combo' must not be empty."));
        try
        {
            _input.PressCombo(combo);
            return Task.FromResult(ToolResult.OkText($"Pressed {combo.ToLowerInvariant()}."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail("Could not press the key: " + ex.Message));
        }
    }
}

public sealed class MouseClickTool : ToolBase
{
    public override string Name => "mouse.click";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Moves the mouse to absolute pixel coordinates and clicks the left button. LAST RESORT ONLY: use ui.click instead whenever the element is visible to UI Automation. Coordinates are usually obtained from a screenshot analysis; a wrong guess clicks the wrong thing.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("x", "integer", true, "Absolute x pixel coordinate on the screen."),
        new SchemaProp("y", "integer", true, "Absolute y pixel coordinate on the screen."),
        new SchemaProp("button", "string", false, "left or right. Defaults to left.", new[] { "left", "right" }));

    private readonly InputSimulator _input;
    public MouseClickTool(InputSimulator input) => _input = input;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var x = ArgInt(args, "x", -1);
        var y = ArgInt(args, "y", -1);
        if (x < 0 || y < 0)
            return Task.FromResult(ToolResult.Fail("x and y must be non-negative pixel coordinates."));
        var button = ArgString(args, "button", "left").ToLowerInvariant();
        try
        {
            _input.MoveMouseTo(x, y);
            Thread.Sleep(30);
            if (button == "right") _input.ClickRight(); else _input.ClickLeft();
            return Task.FromResult(ToolResult.OkText($"Clicked {button} button at ({x}, {y})."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail("Could not click: " + ex.Message));
        }
    }
}

public sealed class MouseScrollTool : ToolBase
{
    public override string Name => "mouse.scroll";
    public override PermissionCategory Category => PermissionCategory.Input;
    public override ToolRisk Risk => ToolRisk.Low;
    public override string Description =>
        "Scrolls the mouse wheel where the cursor currently is. Positive amount scrolls up, negative scrolls down. Use it to move through documents and pages.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("amount", "integer", true, "Notches to scroll: positive up, negative down. e.g. -3 scrolls down three notches."));

    private readonly InputSimulator _input;
    public MouseScrollTool(InputSimulator input) => _input = input;

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var amount = ArgInt(args, "amount");
        if (amount == 0)
            return Task.FromResult(ToolResult.Fail("'amount' must be a non-zero number of notches."));
        try
        {
            _input.Scroll(amount);
            return Task.FromResult(ToolResult.OkText($"Scrolled {Math.Abs(amount)} notch(es) {(amount > 0 ? "up" : "down")}."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail("Could not scroll: " + ex.Message));
        }
    }
}
