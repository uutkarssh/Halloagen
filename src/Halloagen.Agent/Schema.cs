using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.Agent;

/// <summary>Declarative property descriptor used with <see cref="Schema.Object"/>.</summary>
public sealed record SchemaProp(string Name, string Type, bool Required, string Description, string[]? EnumValues = null);

/// <summary>Builds compact JSON schemas for tool arguments.</summary>
public static class Schema
{
    public static string Object(params SchemaProp[] props)
    {
        var properties = new JsonObject();
        var required = new JsonArray();
        foreach (var p in props)
        {
            var prop = new JsonObject { ["type"] = p.Type, ["description"] = p.Description };
            if (p.EnumValues is { Length: > 0 })
            {
                var en = new JsonArray();
                foreach (var v in p.EnumValues) en.Add(v);
                prop["enum"] = en;
            }
            properties[p.Name] = prop;
            if (p.Required) required.Add(p.Name);
        }
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
        };
        if (required.Count > 0) schema["required"] = required;
        return schema.ToJsonString();
    }
}

/// <summary>
/// Lightweight JSON-Schema validation (type check + required properties + enum membership).
/// Enough to reject malformed model output before any tool runs; not a full JSON Schema engine.
/// </summary>
public static class ToolArgumentValidator
{
    public static Result Validate(string argumentsJson, string schemaJson)
    {
        JsonDocument args;
        JsonDocument schema;
        try
        {
            args = JsonDocument.Parse(argumentsJson is { Length: > 0 } ? argumentsJson : "{}");
            schema = JsonDocument.Parse(schemaJson);
        }
        catch (JsonException ex)
        {
            return Result.Failure("invalid-json", $"arguments are not valid JSON ({ex.Message})");
        }

        using (args)
        using (schema)
        {
            var root = args.RootElement;
            var schemaRoot = schema.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return Result.Failure("not-object", "arguments must be a JSON object");

            // required properties
            if (schemaRoot.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
            {
                foreach (var req in required.EnumerateArray())
                {
                    if (req.ValueKind != JsonValueKind.String) continue;
                    var name = req.GetString()!;
                    if (!TryGetPropertyIgnoreCase(root, name, out _))
                        return Result.Failure("missing-argument", $"missing required argument '{name}'");
                }
            }

            // per-property type checks
            if (schemaRoot.TryGetProperty("properties", out var props) && props.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in props.EnumerateObject())
                {
                    if (!TryGetPropertyIgnoreCase(root, prop.Name, out var value) || value.ValueKind == JsonValueKind.Null)
                        continue; // optional absent is fine
                    var typeOk = prop.Value.ValueKind == JsonValueKind.Object && prop.Value.TryGetProperty("type", out var typeEl)
                        ? TypeMatches(typeEl.GetString(), value.ValueKind)
                        : true;
                    if (!typeOk)
                        return Result.Failure("wrong-type", $"'{prop.Name}' must be a {prop.Value.GetProperty("type").GetString()}");

                    if (prop.Value.TryGetProperty("enum", out var en) && en.ValueKind == JsonValueKind.Array && value.ValueKind == JsonValueKind.String)
                    {
                        var allowed = en.EnumerateArray().Select(e => e.GetString()).ToHashSet();
                        if (!allowed.Contains(value.GetString()))
                            return Result.Failure("invalid-value", $"'{prop.Name}' must be one of: {string.Join(", ", allowed)}");
                    }
                }
            }
        }
        return Result.Success();
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value)) return true;
        foreach (var p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }
        return false;
    }

    private static bool TypeMatches(string? schemaType, JsonValueKind kind) => schemaType switch
    {
        "string" => kind is JsonValueKind.String,
        "number" => kind is JsonValueKind.Number,
        "integer" => kind is JsonValueKind.Number,
        "boolean" => kind is JsonValueKind.True or JsonValueKind.False,
        "object" => kind is JsonValueKind.Object,
        "array" => kind is JsonValueKind.Array,
        _ => true
    };
}
