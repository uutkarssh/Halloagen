using Halloagen.Core;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.AI;
using System.Linq;

namespace Halloagen.Providers;

/// <summary>
/// Google Gemini (Generative Language API, v1beta). Function names must match [A-Za-z0-9_], so
/// dotted tool names like "files.search" are sanitized to "files_search" on the wire and mapped back.
/// </summary>
public sealed class GeminiProvider : HttpProviderBase
{
    public GeminiProvider(ProviderConfig config, Security.ISecretStore secrets, HttpClient? http = null)
        : base(config, secrets, http) { }

    public override ModelCapabilities GetCapabilities(string modelId) =>
        CapabilityHeuristics.Detect(ProviderKind.Gemini, modelId);

    public override async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct)
    {
        var key = GetApiKey();
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{Config.BaseUrl.TrimEnd('/')}/v1beta/models?pageSize=200");
        req.Headers.Add("x-goog-api-key", key);
        using var doc = await SendJsonAsync(req, ct);

        var models = new List<ModelInfo>();
        if (doc.RootElement.TryGetProperty("models", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in list.EnumerateArray())
            {
                if (!e.TryGetProperty("name", out var nameEl) || nameEl.ValueKind != JsonValueKind.String) continue;
                var full = nameEl.GetString() ?? "";
                var id = full.StartsWith("models/", StringComparison.Ordinal) ? full["models/".Length..] : full;
                var display = e.TryGetProperty("displayName", out var dn) && dn.ValueKind == JsonValueKind.String ? dn.GetString() : id;
                // Only expose models that accept generateContent calls.
                var usable = !e.TryGetProperty("supportedGenerationMethods", out var methods) ||
                             (methods.ValueKind == JsonValueKind.Array && methods.EnumerateArray().Any(m => m.ValueKind == JsonValueKind.String && m.GetString() == "generateContent"));
                if (usable && id.Length > 0)
                    models.Add(new ModelInfo(id, display, GetCapabilities(id)));
            }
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
        var nameMap = BuildNameMap(request.Tools);
        var body = BuildBody(request);
        var stream = request.Stream && observer is not null;
        var method = stream ? "streamGenerateContent?alt=sse" : "generateContent";
        var model = Sanitize(request.Model);

        using var req = new HttpRequestMessage(HttpMethod.Post, $"{Config.BaseUrl.TrimEnd('/')}/v1beta/models/{model}:{method}");
        req.Headers.Add("x-goog-api-key", key);
        req.Content = new StringContent(body.ToJsonString(Core.Jsonx.Options), Encoding.UTF8, "application/json");

        if (stream) return await StreamResponseAsync(req, nameMap, observer!, ct);

        using var doc = await SendJsonAsync(req, ct);
        return ParseResponse(doc, nameMap);
    }

    internal static string Sanitize(string name) => name.Replace('.', '_');

    internal static Dictionary<string, string> BuildNameMap(IReadOnlyList<ToolDefinition>? tools)
    {
        var map = new Dictionary<string, string>();
        if (tools is null) return map;
        foreach (var t in tools)
            map[Sanitize(t.Name)] = t.Name;
        return map;
    }

    internal static JsonObject BuildBody(ChatRequest request)
    {
        var root = new JsonObject();
        if (!string.IsNullOrEmpty(request.SystemPrompt))
            root["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = request.SystemPrompt }) };

        // Gemini expects alternating user/model contents; consecutive tool results are merged into one content.
        var contents = new JsonArray();
        var pendingResponses = new JsonArray();
        bool hasPending = false;

        void Flush()
        {
            if (!hasPending) return;
            contents.Add(new JsonObject { ["role"] = "function", ["parts"] = pendingResponses });
            pendingResponses = new JsonArray();
            hasPending = false;
        }

        foreach (var m in request.Messages)
        {
            switch (m.Role)
            {
                case ChatRole.System:
                    Flush();
                    contents.Add(new JsonObject { ["role"] = "user", ["parts"] = new JsonArray(new JsonObject { ["text"] = m.Text }) });
                    break;

                case ChatRole.User:
                    Flush();
                    var parts = new JsonArray();
                    if (!string.IsNullOrEmpty(m.Text))
                        parts.Add(new JsonObject { ["text"] = m.Text });
                    foreach (var img in m.Images ?? new List<Core.ImageAttachment>())
                        parts.Add(new JsonObject
                        {
                            ["inline_data"] = new JsonObject
                            {
                                ["mime_type"] = img.MediaType,
                                ["data"] = Convert.ToBase64String(img.Data),
                            }
                        });
                    contents.Add(new JsonObject { ["role"] = "user", ["parts"] = parts });
                    break;

                case ChatRole.Assistant:
                    Flush();
                    var aParts = new JsonArray();
                    if (!string.IsNullOrEmpty(m.Text))
                        aParts.Add(new JsonObject { ["text"] = m.Text });
                    foreach (var c in m.ToolCalls ?? new List<Core.ToolCallRequest>())
                        aParts.Add(new JsonObject
                        {
                            ["functionCall"] = new JsonObject
                            {
                                ["name"] = Sanitize(c.Name),
                                ["args"] = JsonNode.Parse(c.ArgumentsJson) as JsonObject ?? new JsonObject(),
                            }
                        });
                    contents.Add(new JsonObject { ["role"] = "model", ["parts"] = aParts });
                    break;

                case ChatRole.Tool:
                    pendingResponses.Add(new JsonObject
                    {
                        ["functionResponse"] = new JsonObject
                        {
                            ["name"] = Sanitize(m.ToolName ?? ""),
                            ["response"] = new JsonObject { ["result"] = m.Text },
                        }
                    });
                    hasPending = true;
                    break;
            }
        }
        Flush();
        root["contents"] = contents;

        if (request.Tools is { Count: > 0 })
        {
            var decls = new JsonArray();
            foreach (var t in request.Tools)
                decls.Add(new JsonObject
                {
                    ["name"] = Sanitize(t.Name),
                    ["description"] = t.Description,
                    ["parameters"] = JsonNode.Parse(t.ParametersJsonSchema),
                });
            root["tools"] = new JsonArray(new JsonObject { ["functionDeclarations"] = decls });
        }

        root["generationConfig"] = new JsonObject
        {
            ["temperature"] = request.Temperature,
        };
        if (request.MaxTokens is int mt)
            ((JsonObject)root["generationConfig"]!)["maxOutputTokens"] = mt;

        return root;
    }

    internal static ChatResponse ParseResponse(JsonDocument doc, Dictionary<string, string> nameMap)
    {
        var root = doc.RootElement;
        var text = new StringBuilder();
        var calls = new List<Core.ToolCallRequest>();
        string? finish = null;

        if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0)
        {
            var cand = candidates[0];
            if (cand.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
            {
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        text.Append(t.GetString());
                    if (part.TryGetProperty("functionCall", out var fc))
                    {
                        var wireName = fc.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : "";
                        var original = wireName is not null && nameMap.TryGetValue(wireName, out var orig) ? orig : wireName;
                        var args = "{}";
                        if (fc.TryGetProperty("args", out var a) && (a.ValueKind is JsonValueKind.Object))
                            args = a.GetRawText();
                        if (original is { Length: > 0 })
                            calls.Add(new Core.ToolCallRequest { Id = Guid.NewGuid().ToString("N"), Name = original, ArgumentsJson = args });
                    }
                }
            }
            if (cand.TryGetProperty("finishReason", out var fr) && fr.ValueKind == JsonValueKind.String)
                finish = fr.GetString();
        }

        long? prompt = null, completion = null;
        if (root.TryGetProperty("usageMetadata", out var um))
        {
            if (um.TryGetProperty("promptTokenCount", out var p) && p.TryGetInt64(out var pv)) prompt = pv;
            if (um.TryGetProperty("candidatesTokenCount", out var c) && c.TryGetInt64(out var cv)) completion = cv;
        }
        Core.UsageInfo? usage = prompt is not null || completion is not null
            ? new Core.UsageInfo { PromptTokens = prompt ?? 0, CompletionTokens = completion ?? 0 }
            : null;

        return new ChatResponse { Text = text.ToString(), ToolCalls = calls.Count > 0 ? calls : null, Usage = usage, FinishReason = finish };
    }

    private async Task<ChatResponse> StreamResponseAsync(HttpRequestMessage req, Dictionary<string, string> nameMap, IStreamObserver observer, CancellationToken ct)
    {
        using var resp = await SendAsync(req, ResponseMode.HeadersOnly, ct);
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        var text = new StringBuilder();
        var calls = new List<Core.ToolCallRequest>();
        Core.UsageInfo? usage = null;
        string? finish = null;

        // Each SSE data line is one complete generateContent-style response; deltas accumulate client-side.
        await foreach (var sse in SseParser.ReadEventsAsync(reader, ct))
        {
            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(sse.Data); } catch (JsonException) { continue; }
            using (doc)
            {
                var root = doc.RootElement;
                if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0)
                {
                    var cand = candidates[0];
                    if (cand.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var part in parts.EnumerateArray())
                        {
                            if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String && t.GetString() is { Length: > 0 } s)
                            {
                                text.Append(s);
                                observer.OnTextDelta(s);
                            }
                            if (part.TryGetProperty("functionCall", out var fc))
                            {
                                var wireName = fc.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : "";
                                var original = wireName is not null && nameMap.TryGetValue(wireName, out var orig) ? orig : wireName;
                                var args = "{}";
                                if (fc.TryGetProperty("args", out var a) && a.ValueKind == JsonValueKind.Object)
                                    args = a.GetRawText();
                                if (original is { Length: > 0 })
                                    calls.Add(new Core.ToolCallRequest { Id = Guid.NewGuid().ToString("N"), Name = original, ArgumentsJson = args });
                            }
                        }
                    }
                    if (cand.TryGetProperty("finishReason", out var fr) && fr.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(fr.GetString()))
                        finish = fr.GetString();
                }
                if (root.TryGetProperty("usageMetadata", out var um))
                {
                    long p = 0, c = 0;
                    if (um.TryGetProperty("promptTokenCount", out var pc) && pc.TryGetInt64(out var pv)) p = pv;
                    if (um.TryGetProperty("candidatesTokenCount", out var cc) && cc.TryGetInt64(out var cv)) c = cv;
                    if (p > 0 || c > 0) usage = new Core.UsageInfo { PromptTokens = p, CompletionTokens = c };
                }
            }
        }

        return new ChatResponse
        {
            Text = text.ToString(),
            ToolCalls = calls.Count > 0 ? calls : null,
            Usage = usage,
            FinishReason = finish,
        };
    }
}
