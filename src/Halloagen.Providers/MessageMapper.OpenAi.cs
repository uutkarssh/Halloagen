using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.AI;
using Halloagen.Core;

namespace Halloagen.Providers;

/// <summary>Builds OpenAI-protocol request bodies from the provider-neutral ChatRequest.</summary>
internal static class MessageMapper
{
    public static JsonObject ToOpenAiJson(ChatRequest request)
    {
        var root = new JsonObject
        {
            ["model"] = request.Model,
            ["temperature"] = request.Temperature,
        };
        if (request.MaxTokens is int mt) root["max_tokens"] = mt;

        var messages = new JsonArray();
        if (!string.IsNullOrEmpty(request.SystemPrompt))
            messages.Add(new JsonObject { ["role"] = "system", ["content"] = request.SystemPrompt });

        foreach (var m in request.Messages)
        {
            switch (m.Role)
            {
                case ChatRole.System:
                    messages.Add(new JsonObject { ["role"] = "system", ["content"] = m.Text });
                    break;

                case ChatRole.User:
                    if (m.Images is { Count: > 0 })
                    {
                        var parts = new JsonArray();
                        if (!string.IsNullOrEmpty(m.Text))
                            parts.Add(new JsonObject { ["type"] = "text", ["text"] = m.Text });
                        foreach (var img in m.Images)
                            parts.Add(new JsonObject
                            {
                                ["type"] = "image_url",
                                ["image_url"] = new JsonObject
                                {
                                    ["url"] = $"data:{img.MediaType};base64,{Convert.ToBase64String(img.Data)}"
                                }
                            });
                        messages.Add(new JsonObject { ["role"] = "user", ["content"] = parts });
                    }
                    else
                    {
                        messages.Add(new JsonObject { ["role"] = "user", ["content"] = m.Text });
                    }
                    break;

                case ChatRole.Assistant:
                {
                    var am = new JsonObject
                    {
                        ["role"] = "assistant",
                        ["content"] = m.Text.Length > 0 ? m.Text : null,
                    };
                    if (m.ToolCalls is { Count: > 0 })
                    {
                        var calls = new JsonArray();
                        foreach (var c in m.ToolCalls)
                            calls.Add(new JsonObject
                            {
                                ["id"] = c.Id,
                                ["type"] = "function",
                                ["function"] = new JsonObject { ["name"] = c.Name, ["arguments"] = c.ArgumentsJson }
                            });
                        am["tool_calls"] = calls;
                    }
                    messages.Add(am);
                    break;
                }

                case ChatRole.Tool:
                    messages.Add(new JsonObject
                    {
                        ["role"] = "tool",
                        ["tool_call_id"] = m.ToolCallId,
                        ["content"] = m.Text,
                    });
                    break;
            }
        }
        root["messages"] = messages;

        if (request.Tools is { Count: > 0 })
        {
            var tools = new JsonArray();
            foreach (var t in request.Tools)
                tools.Add(new JsonObject
                {
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = t.Name,
                        ["description"] = t.Description,
                        ["parameters"] = JsonNode.Parse(t.ParametersJsonSchema),
                    }
                });
            root["tools"] = tools;
        }

        if (request.Stream) root["stream"] = true;
        return root;
    }
}
