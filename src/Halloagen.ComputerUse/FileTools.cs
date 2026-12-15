using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.Agent;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.ComputerUse;

public sealed class FilesSearchTool : ToolBase
{
    public override string Name => "files.search";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override string Description =>
        "Searches a folder tree for files matching a name fragment and/or extension, and returns matches with size and modified date. Default root is the user's home directory; use the Downloads or Documents folder explicitly when the user mentions it.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("root", "string", false, "Folder to search in. Default: the user's home directory. 'downloads' or 'documents' are also accepted."),
        new SchemaProp("nameContains", "string", false, "Case-insensitive fragment of the file name to match."),
        new SchemaProp("extension", "string", false, "File extension to filter, e.g. '.pdf'."),
        new SchemaProp("maxResults", "integer", false, "Maximum matches to return, default 50."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var root = ResolveRoot(ArgString(args, "root"));
        if (!Directory.Exists(root))
            return Task.FromResult(ToolResult.Fail($"The folder '{root}' does not exist."));

        var nameContains = ArgString(args, "nameContains");
        var extension = ArgString(args, "extension").ToLowerInvariant();
        var maxResults = Math.Clamp(ArgInt(args, "maxResults", 50), 1, 100);
        var comparison = StringComparison.OrdinalIgnoreCase;

        var results = new JsonArray();
        try
        {
            var enumerator = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories);
            foreach (var path in enumerator)
            {
                var name = Path.GetFileName(path);
                if (!string.IsNullOrEmpty(nameContains) && !name.Contains(nameContains, comparison)) continue;
                if (!string.IsNullOrEmpty(extension) && !name.EndsWith(extension, comparison)) continue;

                var info = new FileInfo(path);
                results.Add(new JsonObject
                {
                    ["path"] = path,
                    ["sizeBytes"] = info.Length,
                    ["modified"] = info.LastWriteTime.ToString("yyyy-MM-dd"),
                });
                if (results.Count >= maxResults) break;
            }
        }
        catch (UnauthorizedAccessException) { /* protected folders are skipped */ }
        catch (IOException) { /* files moving during enumeration are skipped */ }

        return Task.FromResult(ToolResult.OkJson(new JsonObject
        {
            ["root"] = root,
            ["matches"] = results.Count,
            ["files"] = results,
            ["note"] = results.Count >= maxResults ? "Result limit reached; narrow the search for more." : "",
        }.ToJsonString()));
    }

    internal static string ResolveRoot(string root)
    {
        if (string.IsNullOrWhiteSpace(root)) return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var lowered = root.Trim().ToLowerInvariant();
        return lowered switch
        {
            "downloads" or "download" => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            "documents" or "docs" or "my documents" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "desktop" => Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "pictures" or "photos" => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            "music" => Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            "videos" => Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            "~" or "home" => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            _ => Environment.ExpandEnvironmentVariables(root),
        };
    }
}

public sealed class FilesReadTool : ToolBase
{
    private const long MaxFileBytes = 512 * 1024;      // refuse files larger than 512 KB
    private const int MaxReturnedChars = 24_000;

    public override string Name => "files.read";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override string Description =>
        "Reads a text file and returns its content. Works for plain-text formats (.txt, .md, .csv, .json, .log, .ini, .xml, code files). PDF and Office documents are NOT supported in this version.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("path", "string", true, "Absolute path of the file to read."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var path = Environment.ExpandEnvironmentVariables(ArgString(args, "path").Trim('"'));
        if (!File.Exists(path))
            return Task.FromResult(ToolResult.Fail($"The file '{path}' does not exist. Use files.search to find it first."));

        var info = new FileInfo(path);
        if (info.Length > MaxFileBytes)
            return Task.FromResult(ToolResult.Fail($"The file is {Format.Bytes(info.Length)}, above the {Format.Bytes(MaxFileBytes)} reading limit. Do not read it directly; work with its name and location."));

        try
        {
            var content = File.ReadAllText(path);
            return Task.FromResult(ToolResult.OkText(Truncate(content, MaxReturnedChars)));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail($"Could not read '{path}': {ex.Message}"));
        }
    }
}

public sealed class FilesWriteTool : ToolBase
{
    public override string Name => "files.write";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Writes text to a file (UTF-8). Creates parent folders as needed. If the file already exists it must be overwritten explicitly with overwrite=true — otherwise the call fails, protecting user data.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("path", "string", true, "Absolute path of the file to create or overwrite."),
        new SchemaProp("content", "string", true, "The full text content to write."),
        new SchemaProp("overwrite", "boolean", false, "Set true only when replacing an existing file is intended. Requires user approval."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var path = Environment.ExpandEnvironmentVariables(ArgString(args, "path").Trim('"'));
        var content = ArgString(args, "content");
        var overwrite = ArgBool(args, "overwrite");

        if (File.Exists(path) && !overwrite)
            return Task.FromResult(ToolResult.Fail($"'{path}' already exists. Pass overwrite=true (after user approval) to replace it, or choose a new name."));

        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, content);
            return Task.FromResult(ToolResult.OkText($"Wrote {content.Length} characters to '{path}'."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail($"Could not write '{path}': {ex.Message}"));
        }
    }
}

public sealed class FilesCreateFolderTool : ToolBase
{
    public override string Name => "files.create_folder";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override ToolRisk Risk => ToolRisk.Low;
    public override string Description => "Creates a folder (including missing parent folders). Safe: existing folders are left untouched.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("path", "string", true, "Absolute path of the folder to create."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var path = Environment.ExpandEnvironmentVariables(ArgString(args, "path").Trim('"'));
        try
        {
            Directory.CreateDirectory(path);
            return Task.FromResult(ToolResult.OkText($"Folder '{path}' is ready."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail($"Could not create '{path}': {ex.Message}"));
        }
    }
}

public sealed class FilesMoveTool : ToolBase
{
    public override string Name => "files.move";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description =>
        "Moves a file into a destination folder, keeping its name. The move never overwrites: if a file with the same name exists there, the call fails instead.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("source", "string", true, "Absolute path of the file to move."),
        new SchemaProp("destinationFolder", "string", true, "Folder to move the file into. Missing folders are created."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var source = Environment.ExpandEnvironmentVariables(ArgString(args, "source").Trim('"'));
        var destFolder = Environment.ExpandEnvironmentVariables(ArgString(args, "destinationFolder").Trim('"'));

        if (!File.Exists(source))
            return Task.FromResult(ToolResult.Fail($"The file '{source}' does not exist."));

        try
        {
            Directory.CreateDirectory(destFolder);
            var destPath = Path.Combine(destFolder, Path.GetFileName(source));
            if (File.Exists(destPath))
                return Task.FromResult(ToolResult.Fail($"'{destPath}' already exists. Nothing was moved; ask the user how to resolve the name conflict."));
            File.Move(source, destPath);
            return Task.FromResult(ToolResult.OkText($"Moved '{source}' to '{destPath}'."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail($"Could not move the file: {ex.Message}"));
        }
    }
}

public sealed class FilesRenameTool : ToolBase
{
    public override string Name => "files.rename";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override ToolRisk Risk => ToolRisk.Medium;
    public override string Description => "Renames a file in place (same folder, new name). Fails if the new name already exists.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("path", "string", true, "Absolute path of the file to rename."),
        new SchemaProp("newName", "string", true, "New file name, e.g. 'notes-v2.txt'."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var path = Environment.ExpandEnvironmentVariables(ArgString(args, "path").Trim('"'));
        var newName = ArgString(args, "newName").Trim();

        if (!File.Exists(path))
            return Task.FromResult(ToolResult.Fail($"The file '{path}' does not exist."));
        if (string.IsNullOrWhiteSpace(newName) || newName.Contains("..") || newName.Contains('/') || newName.Contains('\\') || Path.GetInvalidFileNameChars().Any(newName.Contains))
            return Task.FromResult(ToolResult.Fail($"'{newName}' is not a valid file name."));

        try
        {
            var destPath = Path.Combine(Path.GetDirectoryName(path) ?? ".", newName);
            if (File.Exists(destPath))
                return Task.FromResult(ToolResult.Fail($"'{destPath}' already exists. Nothing was renamed."));
            File.Move(path, destPath);
            return Task.FromResult(ToolResult.OkText($"Renamed to '{destPath}'."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail($"Could not rename: {ex.Message}"));
        }
    }
}

public sealed class FilesDeleteTool : ToolBase
{
    public override string Name => "files.delete";
    public override PermissionCategory Category => PermissionCategory.FileSystem;
    public override ToolRisk Risk => ToolRisk.Destructive;
    public override string Description =>
        "PERMANENTLY deletes a single file (not the Recycle Bin). This is destructive and always requires explicit user approval. Never call it twice; if the user declines, do not retry.";
    public override string ParametersJsonSchema => Schema.Object(
        new SchemaProp("path", "string", true, "Absolute path of the file to delete."));

    public override Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        var path = Environment.ExpandEnvironmentVariables(ArgString(args, "path").Trim('"'));
        if (!File.Exists(path))
            return Task.FromResult(ToolResult.Fail($"The file '{path}' does not exist (maybe already deleted)."));

        try
        {
            File.Delete(path);
            ctx.Log.Log(LogLevel.Warn, "tool", $"Deleted file {path}");
            return Task.FromResult(ToolResult.OkText($"Deleted '{path}' permanently."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ToolResult.Fail($"Could not delete '{path}': {ex.Message}"));
        }
    }
}
