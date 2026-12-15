using System.Runtime.InteropServices;
using System.Linq;

namespace Halloagen.Windows;

/// <summary>
/// Keyboard and mouse control through SendInput. Coordinate-based helpers exist as a fallback for
/// apps without accessibility trees; the assistant is instructed to prefer UI Automation tools.
/// </summary>
public sealed class InputSimulator
{
    private static readonly Dictionary<string, ushort> KeyTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ctrl"] = 0x11, ["control"] = 0x11, ["alt"] = 0x12, ["shift"] = 0x10, ["win"] = 0x5B,
        ["enter"] = 0x0D, ["return"] = 0x0D, ["esc"] = 0x1B, ["escape"] = 0x1B, ["tab"] = 0x09,
        ["space"] = 0x20, ["backspace"] = 0x08, ["delete"] = 0x2E, ["del"] = 0x2E,
        ["home"] = 0x24, ["end"] = 0x23, ["pageup"] = 0x21, ["pagedown"] = 0x22,
        ["left"] = 0x25, ["up"] = 0x26, ["right"] = 0x27, ["down"] = 0x28,
        ["printscreen"] = 0x2C, ["capslock"] = 0x14, ["insert"] = 0x2D,
    };

    static InputSimulator()
    {
        for (ushort vk = 0x41; vk <= 0x5A; vk++) KeyTokens[((char)vk).ToString().ToLowerInvariant()] = vk; // a..z
        for (ushort vk = 0x30; vk <= 0x39; vk++) KeyTokens[vk.ToString()] = vk;                             // 0..9
        for (ushort i = 0; i < 12; i++) KeyTokens[$"f{i + 1}"] = (ushort)(0x70 + i);                         // f1..f12
    }

    public void MoveMouseTo(int x, int y) => NativeMethods.SetCursorPos(x, y);

    public System.Drawing.Point CurrentMousePosition()
    {
        NativeMethods.GetCursorPos(out var pt);
        return new System.Drawing.Point(pt.X, pt.Y);
    }

    public void ClickLeft()
    {
        Send(new[]
        {
            MouseInput(NativeMethods.MOUSEEVENTF_LEFTDOWN),
            MouseInput(NativeMethods.MOUSEEVENTF_LEFTUP),
        });
    }

    public void ClickRight()
    {
        Send(new[]
        {
            MouseInput(NativeMethods.MOUSEEVENTF_RIGHTDOWN),
            MouseInput(NativeMethods.MOUSEEVENTF_RIGHTUP),
        });
    }

    public void DoubleClick()
    {
        ClickLeft();
        Thread.Sleep(40);
        ClickLeft();
    }

    public void ClickAt(int x, int y)
    {
        MoveMouseTo(x, y);
        Thread.Sleep(30);
        ClickLeft();
    }

    /// <summary>Scrolls the wheel: positive ticks scroll up, negative scroll down (each tick is one notch).</summary>
    public void Scroll(int ticks)
    {
        var input = MouseInput(NativeMethods.MOUSEEVENTF_WHEEL);
        input.u.mi.mouseData = (uint)(-ticks * 120);
        Send(new[] { input });
    }

    /// <summary>Types text using KEYEVENTF_UNICODE so no keyboard layout assumptions are needed.</summary>
    public void TypeText(string text)
    {
        foreach (var ch in text)
        {
            if (ch == '\r') { PressKey(0x0D); continue; }
            if (ch == '\n') { PressKey(0x0D); Thread.Sleep(10); continue; }

            var down = KeyUnicode(ch, down: true);
            var up = KeyUnicode(ch, down: false);
            Send(new[] { down, up });
            Thread.Sleep(2);
        }
    }

    /// <summary>Presses a hotkey combination like "ctrl+s", "win+d" or "alt+tab".</summary>
    public void PressCombo(string combo)
    {
        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return;
        var codes = parts.Select(ResolveKey).ToArray();
        if (codes.Any(c => c is null)) return; // unknown key names are silently ignored

        var inputs = new List<NativeMethods.INPUT>();
        foreach (var code in codes)
            inputs.Add(KeyInput(code!.Value, up: false));
        for (int i = codes.Length - 1; i >= 0; i--)
            inputs.Add(KeyInput(codes[i]!.Value, up: true));
        Send(inputs.ToArray());
    }

    public void PressKey(ushort vk) => Send(new[]
    {
        KeyInput(vk, up: false),
        KeyInput(vk, up: true),
    });

    private static ushort? ResolveKey(string token)
    {
        if (KeyTokens.TryGetValue(token, out var vk)) return vk;
        if (token.Length == 1)
        {
            var upper = token.ToUpperInvariant()[0];
            if (upper is >= 'A' and <= 'Z') return (ushort)upper;
            if (upper is >= '0' and <= '9') return (ushort)upper;
        }
        return null;
    }

    private static NativeMethods.INPUT MouseInput(uint flags)
    {
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE };
        input.u.mi.dwFlags = flags;
        return input;
    }

    private static NativeMethods.INPUT KeyInput(ushort vk, bool up)
    {
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD };
        input.u.ki.wVk = vk;
        input.u.ki.dwFlags = up ? NativeMethods.KEYEVENTF_KEYUP : 0;
        return input;
    }

    private static NativeMethods.INPUT KeyUnicode(char ch, bool down)
    {
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD };
        input.u.ki.wVk = 0;
        input.u.ki.wScan = ch;
        input.u.ki.dwFlags = NativeMethods.KEYEVENTF_UNICODE | (down ? 0 : NativeMethods.KEYEVENTF_KEYUP);
        return input;
    }

    private static void Send(NativeMethods.INPUT[] inputs)
    {
        var size = Marshal.SizeOf<NativeMethods.INPUT>();
        var sent = NativeMethods.SendInput((uint)inputs.Length, inputs, size);
        if (sent != inputs.Length)
            throw new InvalidOperationException($"SendInput only accepted {sent}/{inputs.Length} events (another app may block input injection).");
    }
}
