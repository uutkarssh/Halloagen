using System.Text.Json;
using System.IO;
using System.Runtime.InteropServices;
using Halloagen.Agent;
using Halloagen.ComputerUse;
using Halloagen.Core;
using Halloagen.Windows;
using Xunit;

namespace Halloagen.ComputerUse.Tests;

/// <summary>
/// These tests target net8.0-windows and run on the Windows CI runner. They are deliberately
/// non-destructive: no input is injected and nothing is deleted from real user folders; file tools
/// operate on throwaway temp directories only.
/// </summary>

public class FileToolsTests : IDisposable
{
    private readonly string _root;

    public FileToolsTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "halloagen-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* temp cleanup is best-effort */ }
    }

    private static JsonElement Args(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private static ToolContext Ctx() => new()
    {
        CancellationToken = CancellationToken.None,
        Log = NullLogService.Instance,
        Settings = new AppSettings(),
    };

    [Fact]
    public async Task SearchFindsFilesByNameAndExtension()
    {
        File.WriteAllText(Path.Combine(_root, "timetable.pdf"), "pdf");
        File.WriteAllText(Path.Combine(_root, "notes.txt"), "notes");
        Directory.CreateDirectory(Path.Combine(_root, "sub"));
        File.WriteAllText(Path.Combine(_root, "sub", "timetable-v2.pdf"), "pdf2");

        var tool = new FilesSearchTool();
        var result = await tool.ExecuteAsync(Args($"{{\"root\":\"{_root.Replace('\\', '/')}\",\"nameContains\":\"timetable\"}}"), Ctx());

        Assert.True(result.Ok);
        Assert.Contains("timetable.pdf", result.Output);
        Assert.Contains("timetable-v2.pdf", result.Output);
        Assert.DoesNotContain("notes.txt", result.Output);
    }

    [Fact]
    public async Task ReadReturnsFileContent()
    {
        var path = Path.Combine(_root, "readme.md");
        File.WriteAllText(path, "# hello");

        var tool = new FilesReadTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { path })), Ctx());
        Assert.True(result.Ok);
        Assert.Contains("# hello", result.Output);
    }

    [Fact]
    public async Task WriteRefusesToOverwriteWithoutFlag()
    {
        var path = Path.Combine(_root, "existing.txt");
        File.WriteAllText(path, "original");

        var tool = new FilesWriteTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { path, content = "new" })), Ctx());

        Assert.False(result.Ok);
        Assert.Contains("already exists", result.Output);
        Assert.Equal("original", File.ReadAllText(path)); // untouched
    }

    [Fact]
    public async Task WriteWithOverwriteReplacesContent()
    {
        var path = Path.Combine(_root, "replace.txt");
        File.WriteAllText(path, "old");

        var tool = new FilesWriteTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { path, content = "brand new", overwrite = true })), Ctx());

        Assert.True(result.Ok);
        Assert.Equal("brand new", File.ReadAllText(path));
    }

    [Fact]
    public async Task DeleteRemovesFileAndReportsIt()
    {
        var path = Path.Combine(_root, "gone.txt");
        File.WriteAllText(path, "bye");

        var tool = new FilesDeleteTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { path })), Ctx());

        Assert.True(result.Ok);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task DeleteOnMissingFileFailsCleanly()
    {
        var tool = new FilesDeleteTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { path = Path.Combine(_root, "nope.txt") })), Ctx());
        Assert.False(result.Ok);
    }

    [Fact]
    public async Task MoveNeverOverwritesTarget()
    {
        var source = Path.Combine(_root, "move-me.txt");
        File.WriteAllText(source, "data");
        var destFolder = Path.Combine(_root, "target");
        Directory.CreateDirectory(destFolder);
        File.WriteAllText(Path.Combine(destFolder, "move-me.txt"), "conflict");

        var tool = new FilesMoveTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { source, destinationFolder = destFolder })), Ctx());

        Assert.False(result.Ok);
        Assert.Contains("already exists", result.Output);
        Assert.Equal("data", File.ReadAllText(source));
    }

    [Fact]
    public async Task RenameRejectsInvalidNames()
    {
        var path = Path.Combine(_root, "file.txt");
        File.WriteAllText(path, "x");

        var tool = new FilesRenameTool();
        var result = await tool.ExecuteAsync(Args(JsonSerializer.Serialize(new { path, newName = "../evil.txt" })), Ctx());

        Assert.False(result.Ok);
        Assert.True(File.Exists(path));
    }
}

public class ImageMathTests
{
    [Theory]
    [InlineData(1920, 1280, 0.666, 0.001)]   // big screen downscaled
    [InlineData(800, 1280, 1.0, 0.0)]          // small screen untouched
    [InlineData(1280, 1280, 1.0, 0.0)]
    public void ScaleToFitWidth(int source, int max, double expected, double _)
    {
        var scale = ImageMath.ScaleTo(source, max);
        Assert.True(Math.Abs(scale - expected) < 0.01);
    }
}

public class InputStructTests
{
    // Struct layout checks guarantee the P/Invoke signature matches Windows x64 expectations.
    [Fact]
    public void InputStructSizesMatchWin64()
    {
        Assert.Equal(40, Marshal.SizeOf<NativeMethods.INPUT>());
        Assert.Equal(32, Marshal.SizeOf<NativeMethods.MOUSEINPUT>());
        Assert.Equal(24, Marshal.SizeOf<NativeMethods.KEYBDINPUT>());
    }
}

public class ToolSchemaSanityTests
{
    [Fact]
    public void FileToolSchemasAreValidJson()
    {
        var tools = new IAgentTool[]
        {
            new FilesSearchTool(), new FilesReadTool(), new FilesWriteTool(),
            new FilesCreateFolderTool(), new FilesMoveTool(), new FilesRenameTool(), new FilesDeleteTool(),
        };
        foreach (var tool in tools)
        {
            using var doc = JsonDocument.Parse(tool.ParametersJsonSchema);
            Assert.Equal("object", doc.RootElement.GetProperty("type").GetString());
        }
    }
}
