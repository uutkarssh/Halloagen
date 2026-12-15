using System.Text.Json;
using Halloagen.Agent;
using Halloagen.Core;

namespace Halloagen.ComputerUse;

/// <summary>Shared plumbing for computer-use tools: safe argument readers.</summary>
public abstract class ToolBase : IAgentTool
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract PermissionCategory Category { get; }
    public virtual ToolRisk Risk => ToolRisk.Low;
    public abstract string ParametersJsonSchema { get; }
    public abstract Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx);

    protected static bool TryGetArg(JsonElement args, string name, out JsonElement value)
    {
        if (args.ValueKind != JsonValueKind.Object)
        {
            value = default;
            return false;
        }
        if (args.TryGetProperty(name, out value)) return true;
        foreach (var p in args.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }
        return false;
    }

    protected static string ArgString(JsonElement args, string name, string fallback = "")
    {
        if (TryGetArg(args, name, out var el) && el.ValueKind == JsonValueKind.String)
            return el.GetString() ?? fallback;
        return fallback;
    }

    protected static int ArgInt(JsonElement args, string name, int fallback = 0)
    {
        if (TryGetArg(args, name, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out var v))
            return v;
        return fallback;
    }

    protected static bool ArgBool(JsonElement args, string name, bool fallback = false)
    {
        if (TryGetArg(args, name, out var el) && (el.ValueKind is JsonValueKind.True or JsonValueKind.False))
            return el.GetBoolean();
        return fallback;
    }

    protected static string Truncate(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max) return text;
        return text[..(max - 1)] + "\u2026"; // ellipsis, content is plain data
    }
}
