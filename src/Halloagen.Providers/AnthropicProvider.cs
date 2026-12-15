using Halloagen.Core;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.AI;
using System.Linq;

namespace Halloagen.Providers;

/// <summary>Anthropic Messages API (https://docs.anthropic.com). Used natively so tool calling, vision and streaming work properly.</summary>
public sealed class AnthropicProvider : HttpProviderBase
{
    private const string ApiVersion = "2023-06-01";

    public AnthropicProvider(ProviderConfig config, Security.ISecretStore secrets, HttpClient? http = null)
        : base(config, secrets, http) { }

    public override ModelCapabilities GetCapabilities(string modelId) =>
        CapabilityHeuristics.Detect(ProviderKind.Anthropic, modelId);

    public override async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct)
    {
        var key = GetApiKey();
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{Config.BaseUrl.TrimEnd('/')}/v1/models?limit=100");
        SetAuth(req, key);
        using var doc = await SendJsonAsync(req, ct);

        var models = new List<ModelInfo>();
        if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in data.EnumerateArray())
                if (e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() is { } mid)
                    models.Add(new ModelInfo(mid, mid, GetCapabilities(mid)));
        }
        return models;
    }

    public override async Task<ConnectionTestResult> ValidateConnectionAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var models = await ListModelsAsync(ct);
            return ConnectionTestResult.Success(
                $"Connected. {models.Count} model(s) visible at {Config.BaseUrl}.",
                sw.ElapsedMilliseconds,
                models.Select(m => m.Id).Take(5).ToList());
        }
        catch (ProviderException ex) { return ConnectionTestResult.Fail(ex.UserMessage, sw.ElapsedMilliseconds); }
        catch (Exception ex) { return ConnectionTestResult.Fail("Unexpected error: " + ex.Message, sw.ElapsedMilliseconds); }
    }

    public override async Task<ChatResponse> SendChatAsync(ChatRequest request, IStreamObserver? observer, CancellationToken ct)
    {
        var key = GetApiKey();
        var body = BuildBody(request);
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{Config.BaseUrl.TrimEnd('/')}/v1/messages");
        SetAuth(req, key);
        req.Content = new StringContent(body.ToJsonString(Core.Jsonx.Options), Encoding.UTF8, "application/json");

        if (request.Stream && observer is not null)
            return await StreamResponseAsync(req, observer, ct);

        using var doc = await SendJsonAsync(req, ct);
        return ParseFull(doc);
    }

    private void SetAuth(HttpRequestMessage req, string key)
    {
        req.Headers.Add("x-api-key", key);
        req.Headers.Add("anthropic-version", ApiVersion);
    }

    internal static JsonObject BuildBody(ChatRequest request)
    {
        var root = new JsonObject
        {
            ["model"] = request.Model,
            ["max_tokens"] = request.MaxTokens ?? 2048,
            ["temperature"] = request.Temperature,
        };
        if (!string.IsNullOrEmpty(request.SystemPrompt)) root["system"] = request.SystemPrompt;

        // Anthropic requires alternating turns; consecutive tool results merge into one user message,
        // and a user message that directly follows tool results joins that same turn.
        var messages = new JsonArray();
        var pendingToolResults = new JsonArray();
        bool hasPendingToolResults = false;

        void FlushToolResults()
        {
            if (!hasPendingToolResults) return;
            messages.Add(new JsonObject { ["role"] = "user", ["content"] = pendingToolResults });
            pendingToolResults = new JsonArray();
            hasPendingToolResults = false;
        }

        foreach (var m in request.Messages)
        {
            switch (m.Role)
            {
                case ChatRole.User:
                {
                    // Blocks land in the target array directly (fresh content, or the pending
                    // tool-result turn) to avoid reparenting nodes between arrays.
                    JsonArray target = hasPendingToolResults ? pendingToolResults : new JsonArray();
                    if (!string.IsNullOrEmpty(m.Text))
                        target.Add(new JsonObject { ["type"] = "text", ["text"] = m.Text });
                    foreach (var img in m.Images ?? new List<Core.ImageAttachment>())
                        target.Add(new JsonObject
                        {
                            ["type"] = "image",
                            ["source"] = new JsonObject
                            {
                                ["type"] = "base64",
                                ["media_type"] = img.MediaType,
                                ["data"] = Convert.ToBase64String(img.Data),
                            }
                        });

                    if (hasPendingToolResults)
                    {
                        // merge tool_result blocks and this turn's text/images into ONE user message
                        messages.Add(new JsonObject { ["role"] = "user", ["content"] = pendingToolResults });
                        pendingToolResults = new JsonArray();
                        hasPendingToolResults = false;
                    }
                    else
                    {
                        messages.Add(new JsonObject { ["role"] = "user", ["content"] = target });
                    }
                    break;
                }

                case ChatRole.Assistant:
                    FlushToolResults();
                    var aContent = new JsonArray();
                    if (!string.IsNullOrEmpty(m.Text))
                        aContent.Add(new JsonObject { ["type"] = "text", ["text"] = m.Text });
                    foreach (var c in m.ToolCalls ?? new List<Core.ToolCallRequest>())
                        aContent.Add(new JsonObject
                        {
                            ["type"] = "tool_use",
                            ["id"] = c.Id,
                            ["name"] = c.Name,
                            ["input"] = JsonNode.Parse(c.ArgumentsJson) as JsonObject ?? new JsonObject(),
                        });
                    messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = aContent });
                    break;

                case ChatRole.Tool:
                    pendingToolResults.Add(new JsonObject
                    {
                        ["type"] = "tool_result",
                        ["tool_use_id"] = m.ToolCallId,
                        ["content"] = m.Text,
                    });
                    hasPendingToolResults = true;
                    break;

                case ChatRole.System:
                    FlushToolResults();
                    messages.Add(new JsonObject { ["role"] = "user", ["content"] = m.Text });
                    break;
            }
        }
        FlushToolResults();
        root["messages"] = messages;

        if (request.Tools is { Count: > 0 })
        {
            var tools = new JsonArray();
            foreach (var t in request.Tools)
                tools.Add(new JsonObject
                {
                    ["name"] = t.Name,
                    ["description"] = t.Description,
                    ["input_schema"] = JsonNode.Parse(t.ParametersJsonSchema),
                });
            root["tools"] = tools;
        }

        if (request.Stream) root["stream"] = true;
        return root;
    }

    internal static ChatResponse ParseFull(JsonDocument doc)
    {
        var root = doc.RootElement;
        var text = new StringBuilder();
        var calls = new List<Core.ToolCallRequest>();

        if (root.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
        {
            foreach (var block in content.EnumerateArray())
            {
                var type = block.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
                if (type == "text" && block.TryGetProperty("text", out var tx) && tx.ValueKind == JsonValueKind.String)
                    text.Append(tx.GetString());
                else if (type == "tool_use")
                {
                    var id = block.TryGetProperty("id", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString() : Guid.NewGuid().ToString("N");
                    var name = block.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
                    var inputJson = "{}";
                    if (block.TryGetProperty("input", out var input) && input.ValueKind == JsonValueKind.Object)
                        inputJson = input.GetRawText();
                    if (name is not null)
                        calls.Add(new Core.ToolCallRequest { Id = id!, Name = name, ArgumentsJson = inputJson });
                }
            }
        }

        var usage = ParseUsage(root);
        string? finish = root.TryGetProperty("stop_reason", out var sr) && sr.ValueKind == JsonValueKind.String ? sr.GetString() : null;

        return new ChatResponse
        {
            Text = text.ToString(),
            ToolCalls = calls.Count > 0 ? calls : null,
            Usage = usage,
            FinishReason = finish,
        };
    }

    private static Core.UsageInfo? ParseUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var u) || u.ValueKind != JsonValueKind.Object) return null;
        long prompt = 0, completion = 0;
        if (u.TryGetProperty("input_tokens", out var p) && p.TryGetInt64(out var pv)) prompt = pv;
        if (u.TryGetProperty("output_tokens", out var c) && c.TryGetInt64(out var cv)) completion = cv;
        if (prompt == 0 && completion == 0) return null;
        return new Core.UsageInfo { PromptTokens = prompt, CompletionTokens = completion };
    }

    private async Task<ChatResponse> StreamResponseAsync(HttpRequestMessage req, IStreamObserver observer, CancellationToken ct)
    {
        using var resp = await SendAsync(req, ResponseMode.HeadersOnly, ct);
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        var text = new StringBuilder();
        var tools = new SortedDictionary<int, (string Id, string Name, StringBuilder Args)>();
        long inputTokens = 0, outputTokens = 0;
        string? finish = null;

        await foreach (var sse in SseParser.ReadEventsAsync(reader, ct))
        {
            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(sse.Data); } catch (JsonException) { continue; }
            using (doc)
            {
                var root = doc.RootElement;
                var type = root.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;

                if (type == "message_start" && root.TryGetProperty("message", out var msg))
                {
                    if (msg.TryGetProperty("usage", out var u) && u.TryGetProperty("input_tokens", out var p) && p.TryGetInt64(out var pv))
                        inputTokens = pv;
                }
                else if (type == "content_block_start" && root.TryGetProperty("index", out var ix) && ix.TryGetInt32(out var index))
                {
                    if (root.TryGetProperty("content_block", out var cb))
                    {
                        var cbType = cb.TryGetProperty("type", out var ct2) && ct2.ValueKind == JsonValueKind.String ? ct2.GetString() : null;
                        if (cbType == "tool_use")
                        {
                            var id = cb.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : "";
                            var name = cb.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String ? nm.GetString() : "";
                            tools[index] = (id ?? "", name ?? "", new StringBuilder());
                        }
                    }
                }
                else if (type == "content_block_delta" && root.TryGetProperty("index", out var ix2) && ix2.TryGetInt32(out var dindex))
                {
                    if (root.TryGetProperty("delta", out var delta))
                    {
                        var dType = delta.TryGetProperty("type", out var dt) && dt.ValueKind == JsonValueKind.String ? dt.GetString() : null;
                        if (dType == "text_delta" && delta.TryGetProperty("text", out var tx) && tx.ValueKind == JsonValueKind.String)
                        {
                            var s = tx.GetString();
                            if (!string.IsNullOrEmpty(s)) { text.Append(s); observer.OnTextDelta(s); }
                        }
                        else if (dType == "input_json_delta" && delta.TryGetProperty("partial_json", out var pj) && pj.ValueKind == JsonValueKind.String)
                        {
                            if (tools.TryGetValue(dindex, out var acc))
                                acc.Args.Append(pj.GetString());
                        }
                    }
                }
                else if (type == "message_delta")
                {
                    if (root.TryGetProperty("delta", out var d) && d.TryGetProperty("stop_reason", out var sr) && sr.ValueKind == JsonValueKind.String)
                        finish = sr.GetString();
                    if (root.TryGetProperty("usage", out var u2) && u2.TryGetProperty("output_tokens", out var ot) && ot.TryGetInt64(out var otv))
                        outputTokens = otv;
                }
            }
        }

        var calls = tools.Values
            .Where(a => a.Name.Length > 0)
            .Select(a => new Core.ToolCallRequest
            {
                Id = string.IsNullOrEmpty(a.Id) ? Guid.NewGuid().ToString("N") : a.Id,
                Name = a.Name,
                ArgumentsJson = a.Args.Length == 0 ? "{}" : a.Args.ToString(),
            })
            .ToList();

        Core.UsageInfo? usage = (inputTokens > 0 || outputTokens > 0)
            ? new Core.UsageInfo { PromptTokens = inputTokens, CompletionTokens = outputTokens }
            : null;

        return new ChatResponse
        {
            Text = text.ToString(),
            ToolCalls = calls.Count > 0 ? calls : null,
            Usage = usage,
            FinishReason = finish,
        };
    }
}
