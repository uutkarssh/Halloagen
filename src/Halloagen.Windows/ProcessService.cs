using System.IO;
using Halloagen.Core;
using System.Diagnostics;
using System.Linq;

namespace Halloagen.Windows;

public sealed record AppInfo(string Name, string Path);

/// <summary>
/// Launches installed applications (Start Menu shortcuts), known folders and web URLs.
/// Direct execution of .exe/.bat/.cmd/.ps1 paths is deliberately refused — the assistant may only
/// open the shortcuts the user themselves can see, never arbitrary binaries the model invents.
/// </summary>
public sealed class ProcessService
{
    private static readonly string[] DangerousExtensions = { ".exe", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".msi", ".scr", ".com" };

    public Result OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            return Result.Failure("invalid-url", "Only http(s) URLs can be opened.");
        try
        {
            Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure("open-failed", $"Could not open the URL: {ex.Message}");
        }
    }

    public Result OpenFolder(string path)
    {
        if (!Directory.Exists(path))
            return Result.Failure("folder-not-found", $"The folder '{path}' does not exist.");
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure("open-failed", $"Could not open the folder: {ex.Message}");
        }
    }

    /// <summary>Opens a known user folder: downloads, desktop, documents, pictures, music, videos.</summary>
    public Result OpenKnownFolder(string name)
    {
        var folder = name.Trim().ToLowerInvariant() switch
        {
            "downloads" or "download" => (Environment.SpecialFolder.UserProfile, "Downloads"),
            "desktop" => (Environment.SpecialFolder.Desktop, ""),
            "documents" or "docs" or "documents/my documents" => (Environment.SpecialFolder.MyDocuments, ""),
            "pictures" or "photos" => (Environment.SpecialFolder.MyPictures, ""),
            "pictures/photos" => (Environment.SpecialFolder.MyPictures, ""),
            "music" => (Environment.SpecialFolder.MyMusic, ""),
            "videos" or "video" => (Environment.SpecialFolder.MyVideos, ""),
            _ => (Environment.SpecialFolder.UserProfile, "")
        };
        var path = Path.Combine(Environment.GetFolderPath(folder.Item1), folder.Item2);
        if (!Directory.Exists(path))
            return Result.Failure("folder-not-found", $"The folder '{name}' was not found on this computer.");
        return OpenFolder(path);
    }

    public IReadOnlyList<AppInfo> ListStartMenuApps(int limit = 500)
    {
        var apps = new List<AppInfo>();
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
        };
        foreach (var root in roots.Where(r => !string.IsNullOrEmpty(r)))
        {
            try
            {
                foreach (var lnk in Directory.EnumerateFiles(root, "*.lnk", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileNameWithoutExtension(lnk);
                    if (!string.IsNullOrWhiteSpace(name) && apps.All(a => !string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
                        apps.Add(new AppInfo(name, lnk));
                    if (apps.Count >= limit) return apps;
                }
            }
            catch (IOException) { /* permission or IO problems are skipped, not fatal */ }
        }
        return apps;
    }

    public Result LaunchApp(string nameOrPath)
    {
        var trimmed = nameOrPath.Trim().Trim('"');

        if (Path.GetExtension(trimmed).ToLowerInvariant() is { Length: > 0 } ext && DangerousExtensions.Contains(ext))
            return Result.Failure("blocked-binary", "Direct execution of program files is not allowed. Launch apps by their Start Menu name (e.g. 'Notepad', 'Chrome').");

        if (File.Exists(trimmed) && string.Equals(Path.GetExtension(trimmed), ".lnk", StringComparison.OrdinalIgnoreCase))
            return StartProcess(trimmed);

        var matches = ListStartMenuApps()
            .Where(a => a.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (matches.Count == 0)
            matches = ListStartMenuApps()
                .Where(a => a.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
                .ToList();
        if (matches.Count == 0)
            return Result.Failure("app-not-found", $"No installed app named '{trimmed}' was found in the Start Menu.");

        return StartProcess(matches[0].Path);
    }

    private static Result StartProcess(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure("launch-failed", $"Could not launch '{Path.GetFileNameWithoutExtension(path)}': {ex.Message}");
        }
    }
}
