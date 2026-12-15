using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using System.Linq;

namespace Halloagen.Windows;

public sealed record ElementInfo(
    string Name,
    string AutomationId,
    string ControlType,
    string? Value,
    int Depth,
    int X, int Y, int Width, int Height);

/// <summary>
/// UI Automation wrapper (UIA3). Semantic, accessibility-tree interaction: the assistant prefers
/// these calls over blind coordinate clicking.
/// </summary>
public sealed class UiAutomationService : IDisposable
{
    private readonly UIA3Automation _automation = new();

    public void Dispose()
    {
        try { _automation.Dispose(); } catch { /* ignore */ }
    }

    /// <summary>Returns a compact tree of the window's interactive elements.</summary>
    public IReadOnlyList<ElementInfo> InspectWindow(IntPtr hwnd, int maxDepth = 4, int maxNodes = 400)
    {
        var window = _automation.FromHandle(hwnd);
        var result = new List<ElementInfo>();
        Walk(window, 0, maxDepth, maxNodes, result);
        return result;
    }

    /// <summary>All visible text of text-bearing elements in a window.</summary>
    public string ReadWindowText(IntPtr hwnd)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var el in SafeDescendants(_automation.FromHandle(hwnd)))
        {
            var controlType = SafeControlType(el);
            if (controlType is not (ControlType.Text or ControlType.Edit or ControlType.Document or ControlType.Header or ControlType.TitleBar or ControlType.MenuItem or ControlType.Button))
                continue;
            var text = SafeName(el);
            if (!string.IsNullOrWhiteSpace(text)) sb.AppendLine(text);
            if (sb.Length > 40000) break;
        }
        return sb.ToString();
    }

    /// <summary>Clicks an element located by automation id (exact) or visible name (contains).</summary>
    public bool TryClick(IntPtr hwnd, string? automationId, string? nameContains)
    {
        var element = FindElement(hwnd, automationId, nameContains);
        if (element is null) return false;
        element.Click();
        return true;
    }

    /// <summary>Clears and sets the text of an edit field located by name.</summary>
    public bool TrySetText(IntPtr hwnd, string? automationId, string? nameContains, string value)
    {
        var element = FindElement(hwnd, automationId, nameContains);
        if (element is null) return false;
        try
        {
            var textBox = element.AsTextBox();
            textBox.Text = value; // Value/ValuePattern based
            return true;
        }
        catch
        {
            return false;
        }
    }

    private AutomationElement? FindElement(IntPtr hwnd, string? automationId, string? nameContains)
    {
        var window = _automation.FromHandle(hwnd);
        foreach (var el in SafeDescendants(window))
        {
            if (!string.IsNullOrEmpty(automationId) && string.Equals(SafeAutomationId(el), automationId, StringComparison.OrdinalIgnoreCase))
                return el;
        }
        if (!string.IsNullOrEmpty(nameContains))
        {
            foreach (var el in SafeDescendants(window))
            {
                var elementName = SafeName(el);
                if (elementName.Contains(nameContains, StringComparison.OrdinalIgnoreCase))
                    return el;
            }
        }
        return null;
    }

    private static void Walk(AutomationElement element, int depth, int maxDepth, int maxNodes, List<ElementInfo> into)
    {
        if (depth > maxDepth || into.Count >= maxNodes) return;

        foreach (var child in SafeChildren(element))
        {
            if (into.Count >= maxNodes) return;
            into.Add(new ElementInfo(
                SafeName(child),
                SafeAutomationId(child),
                SafeControlTypeName(child),
                SafeValue(child),
                depth + 1,
                child.BoundingRectangle.X, child.BoundingRectangle.Y,
                child.BoundingRectangle.Width, child.BoundingRectangle.Height));
            Walk(child, depth + 1, maxDepth, maxNodes, into);
        }
    }

    private static System.Collections.Generic.IEnumerable<AutomationElement> SafeChildren(AutomationElement element)
    {
        try { return element.FindAllChildren(); }
        catch { return Array.Empty<AutomationElement>(); }
    }

    private static System.Collections.Generic.IEnumerable<AutomationElement> SafeDescendants(AutomationElement element)
    {
        try
        {
            // Cap the walk: huge trees (browsers) make full FindAllDescendants slow.
            var all = element.FindAllDescendants();
            return all.Length > 2500 ? all.Take(2500).ToArray() : all;
        }
        catch { return Array.Empty<AutomationElement>(); }
    }

    private static string SafeName(AutomationElement el)
    {
        try { return el.Properties.Name.ValueOrDefault ?? ""; }
        catch { return ""; }
    }

    private static string SafeAutomationId(AutomationElement el)
    {
        try { return el.Properties.AutomationId.ValueOrDefault ?? ""; }
        catch { return ""; }
    }

    private static ControlType? SafeControlType(AutomationElement el)
    {
        try { return el.Properties.ControlType.ValueOrDefault; }
        catch { return null; }
    }

    private static string SafeControlTypeName(AutomationElement el) => SafeControlType(el)?.ToString() ?? "Unknown";

    private static string? SafeValue(AutomationElement el)
    {
        try
        {
            var tb = el.AsTextBox();
            var value = tb.Text;
            return string.IsNullOrWhiteSpace(value) ? null : (value.Length > 120 ? value[..117] + "..." : value);
        }
        catch { return null; }
    }
}
