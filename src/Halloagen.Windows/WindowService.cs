using System.Diagnostics;
using System.Text;
using System.Linq;

namespace Halloagen.Windows;

public sealed record WindowInfo(IntPtr Handle, string Title, string ProcessName, uint ProcessId, bool IsFocused);

/// <summary>Top-level window enumeration, focusing and state changes via user32.</summary>
public sealed class WindowService
{
    public IReadOnlyList<WindowInfo> ListWindows()
    {
        var results = new List<WindowInfo>();
        var foreground = NativeMethods.GetForegroundWindow();

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd)) return true;
            var title = ReadTitle(hWnd);
            if (string.IsNullOrWhiteSpace(title)) return true;
            NativeMethods.GetWindowThreadProcessId(hWnd, out var pid);
            results.Add(new WindowInfo(hWnd, title, SafeProcessName(pid), pid, hWnd == foreground));
            return true;
        }, IntPtr.Zero);

        return results
            .OrderByDescending(w => w.IsFocused)
            .ThenBy(w => w.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public WindowInfo? FindWindow(string titlePart)
    {
        var windows = ListWindows();
        return windows.FirstOrDefault(w => string.Equals(w.Title, titlePart, StringComparison.OrdinalIgnoreCase))
            ?? windows.FirstOrDefault(w => w.Title.Contains(titlePart, StringComparison.OrdinalIgnoreCase));
    }

    public bool FocusWindow(string titlePart)
    {
        var target = FindWindow(titlePart);
        if (target is null) return false;
        return NativeMethods.SetForegroundWindow(target.Handle);
    }

    /// <summary>state: "minimize" | "maximize" | "restore".</summary>
    public bool SetWindowState(string titlePart, string state)
    {
        var target = FindWindow(titlePart);
        if (target is null) return false;
        var cmd = state.ToLowerInvariant() switch
        {
            "minimize" => NativeMethods.SW_MINIMIZE,
            "maximize" => NativeMethods.SW_MAXIMIZE,
            "restore" => NativeMethods.SW_RESTORE,
            _ => NativeMethods.SW_RESTORE
        };
        return NativeMethods.ShowWindow(target.Handle, cmd);
    }

    public WindowInfo? GetForegroundWindow()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;
        NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
        return new WindowInfo(hwnd, ReadTitle(hwnd), SafeProcessName(pid), pid, true);
    }

    private static string ReadTitle(IntPtr hWnd)
    {
        var len = NativeMethods.GetWindowTextLength(hWnd);
        if (len <= 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string SafeProcessName(uint pid)
    {
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return process.ProcessName;
        }
        catch
        {
            return "unknown";
        }
    }
}
