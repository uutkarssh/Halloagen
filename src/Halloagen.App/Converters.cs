using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Halloagen.Core;

namespace Halloagen.App;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        value is Visibility.Visible;
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value is bool b ? !b : false;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => value is bool b ? !b : false;
}

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) =>
        value is Visibility.Collapsed;
}

public sealed class EnumToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? parameter, CultureInfo c) =>
        value?.ToString() == parameter?.ToString();
    public object ConvertBack(object? value, Type t, object? parameter, CultureInfo c) =>
        value is true ? Enum.Parse(Nullable.GetUnderlyingType(t) ?? t, parameter!.ToString()!) : Binding.DoNothing;
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) =>
        value is null ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => Binding.DoNothing;
}

public sealed class StatusToBrushConverter : IValueConverter
{
    private static readonly Dictionary<string, string> Map = new()
    {
        ["Completed"] = "Brush.Success",
        ["Failed"] = "Brush.Danger",
        ["Cancelled"] = "Brush.TextSecondary",
        ["Running"] = "Brush.Accent",
        ["Paused"] = "Brush.Warning",
        ["AwaitingApproval"] = "Brush.Warning",
    };

    public object Convert(object? value, Type t, object? p, CultureInfo c)
    {
        var key = value?.ToString() ?? "";
        var brush = Map.GetValueOrDefault(key, "Brush.TextSecondary");
        try { return Application.Current.FindResource(brush); }
        catch { return System.Windows.Media.Brushes.Gray; }
    }
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => Binding.DoNothing;
}

public sealed class StatusToGlyphConverter : IValueConverter
{
    private static readonly Dictionary<string, string> Map = new()
    {
        ["Completed"] = "\u2713",      // check
        ["Failed"] = "\u2715",        // x
        ["Cancelled"] = "\u2013",     // dash
        ["Running"] = "\u25B8",       // play triangle
        ["Paused"] = "\u2016",         // double bar
        ["Pending"] = "\u2022",
        ["Skipped"] = "\u2013",
        ["AwaitingApproval"] = "!",
    };

    public object Convert(object? value, Type t, object? p, CultureInfo c) =>
        Map.GetValueOrDefault(value?.ToString() ?? "", "\u2022");
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => Binding.DoNothing;
}
