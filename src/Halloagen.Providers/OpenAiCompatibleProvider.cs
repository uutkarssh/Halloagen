using System.Net.Http.Headers;
using Halloagen.Core;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.AI;
using static Halloagen.Core.Jsonx;
using System.Linq;

namespace Halloagen.Providers;

/// <summary>
/// The OpenAI Chat Completions protocol. One implementation covers OpenAI, Z.ai (GLM), DeepSeek,
/// OpenRouter, Ollama, LM Studio and any custom OpenAI-compatible server because they only differ
/// in base URL and key requirements.
/// </summary>
public sealed class OpenAiCompatibleProvider : HttpProviderBase
{
    public OpenAiCompatibleProvider(ProviderConfig config, Security.ISecretStore secrets, HttpClient? http = null)
        : base(config, secrets, http) { }

    protected override bool RequiresApiKey =>
        Config.TemplateId is not ("ollama" or "lmstudio") && !Config.BaseUrl.Contains("//localhost", StringComparison.OrdinalIgnoreCase) && !Config.BaseUrl.Contains("//127.0.0.1", StringComparison.OrdinalIgnoreCase);

    public override ModelCapabilities GetCapabilities(string modelId) =>
        CapabilityHeuristics.Detect(ProviderKind.OpenAiCompatible, modelId);

    public override async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct)
    {
        var key = GetApiKey();
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{Config.BaseUrl.TrimEnd('/')}/models");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var doc = await SendJsonAsync(req, ct);

        var models = new List<ModelInfo>();
        if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in data.EnumerateArray())
            {
                if (e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() is { } mid)
                    models.Add(new ModelInfo(mid, mid, GetCapabilities(mid)));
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
        catch (ProviderException ex)
        {
            return ConnectionTestResult.Fail(ex.UserMessage, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            return ConnectionTestResult.Fail("Unexpected error while testing the connection: " + ex.Message, sw.ElapsedMilliseconds);
        }
    }

    public override async Task<ChatResponse> SendChatAsync(ChatRequest request, IStreamObserver? observer, CancellationToken ct)
    {
        var key = GetApiKey();
        var body = BuildRequestBody(request);
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{Config.BaseUrl.TrimEnd('/')}/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        req.Content = new StringContent(body.ToJsonString(Options), Encoding.UTF8, "application/json");

        var streamRequested = request.Stream && observer is not null;
        if (streamRequested)
            return await StreamResponseAsync(req, observer!, ct);

        using var doc = await SendJsonAsync(req, ct);
        return ParseFullResponse(doc);
    }

    internal static JsonObject BuildRequestBody(ChatRequest request) => MessageMapper.ToOpenAiJson(request);

    internal static ChatResponse ParseFullResponse(JsonDocument doc)
    {
        string text = "";
        List<Core.ToolCallRequest>? calls = null;
        string? finish = null;
        var root = doc.RootElement;

        if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
        {
            var choice = choices[0];
            if (choice.TryGetProperty("message", out var message))
            {
                if (message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                    text = content.GetString() ?? "";
                calls = ParseToolCalls(message);
            }
            if (choice.TryGetProperty("finish_reason", out var fr) && fr.ValueKind == JsonValueKind.String)
                finish = fr.GetString();
        }

        return new ChatResponse { Text = text, ToolCalls = calls, Usage = ParseUsage(root), FinishReason = finish };
    }

    internal static List<Core.ToolCallRequest>? ParseToolCalls(JsonElement message)
    {
        if (!message.TryGetProperty("tool_calls", out var tcs) || tcs.ValueKind != JsonValueKind.Array || tcs.GetArrayLength() == 0)
            return null;

        var calls = new List<Core.ToolCallRequest>();
        foreach (var tc in tcs.EnumerateArray())
        {
            var id = tc.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : Guid.NewGuid().ToString("N");
            if (!tc.TryGetProperty("function", out var fn)) continue;
            var name = fn.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
            var args = fn.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString() : "{}";
            if (name is not null)
                calls.Add(new Core.ToolCallRequest { Id = id ?? Guid.NewGuid().ToString("N"), Name = name, ArgumentsJson = string.IsNullOrWhiteSpace(args) ? "{}" : args });
        }
        return calls.Count > 0 ? calls : null;
    }

    internal static Core.UsageInfo? ParseUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var u) || u.ValueKind != JsonValueKind.Object) return null;
        long prompt = 0, completion = 0;
        if (u.TryGetProperty("prompt_tokens", out var p) && p.TryGetInt64(out var pv)) prompt = pv;
        if (u.TryGetProperty("completion_tokens", out var c) && c.TryGetInt64(out var cv)) completion = cv;
        if (prompt == 0 && completion == 0) return null;
        return new Core.UsageInfo { PromptTokens = prompt, CompletionTokens = completion };
    }

    private async Task<ChatResponse> StreamResponseAsync(HttpRequestMessage req, IStreamObserver observer, CancellationToken ct)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await SendAsync(req, ResponseMode.HeadersOnly, ct);
        }
        catch (ProviderException)
        {
            throw;
        }

        try
        {
            using (resp)
            using (var stream = await resp.Content.ReadAsStreamAsync(ct))
            using (var reader = new StreamReader(stream))
            {
                var text = new StringBuilder();
                var tools = new SortedDictionary<int, ToolCallAccumulator>();
                string? finish = null;
                Core.UsageInfo? usage = null;

                await foreach (var sse in SseParser.ReadEventsAsync(reader, ct))
                {
                    if (sse.Data == "[DONE]") break;
                    JsonDocument? chunk = null;
                    try { chunk = JsonDocument.Parse(sse.Data); } catch (JsonException) { continue; }
                    using (chunk)
                    {
                        var root = chunk.RootElement;
                        if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
                        {
                            var choice = choices[0];
                            if (choice.TryGetProperty("delta", out var delta))
                            {
                                if (delta.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String && c.GetString() is { Length: > 0 } deltaText)
                                {
                                    text.Append(deltaText);
                                    observer.OnTextDelta(deltaText);
                                }
                                if (delta.TryGetProperty("tool_calls", out var tcs) && tcs.ValueKind == JsonValueKind.Array)
                                    AccumulateToolDeltas(tcs, tools);
                            }
                            if (choice.TryGetProperty("finish_reason", out var fr) && fr.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(fr.GetString()))
                                finish = fr.GetString();
                        }
                        var u = ParseUsage(root);
                        if (u is not null) usage = u;
                    }
                }

                var calls = tools.Values
                    .Where(a => a.Name.Length > 0)
                    .Select(a => new Core.ToolCallRequest
                    {
                        Id = string.IsNullOrEmpty(a.Id) ? Guid.NewGuid().ToString("N") : a.Id,
                        Name = a.Name.ToString(),
                        ArgumentsJson = a.Args.Length == 0 ? "{}" : a.Args.ToString()
                    })
                    .ToList();

                return new ChatResponse
                {
                    Text = text.ToString(),
                    ToolCalls = calls.Count > 0 ? calls : null,
                    Usage = usage,
                    FinishReason = finish
                };
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (ProviderException) { throw; }
        catch (Exception ex)
        {
            throw new ProviderException(ProviderError.BadResponse,
                $"'{Config.DisplayName}' interrupted the response stream. Try again. ({ex.GetType().Name})", ex);
        }
    }

    private static void AccumulateToolDeltas(JsonElement tcs, SortedDictionary<int, ToolCallAccumulator> tools)
    {
        foreach (var tc in tcs.EnumerateArray())
        {
            var idx = tc.TryGetProperty("index", out var ix) && ix.ValueKind == JsonValueKind.Number && ix.TryGetInt32(out var i) ? i : 0;
            if (!tools.TryGetValue(idx, out var acc)) tools[idx] = acc = new ToolCallAccumulator();
            if (tc.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String && idEl.GetString() is { Length: > 0 } idValue)
                acc.Id = idValue;
            if (tc.TryGetProperty("function", out var fn))
            {
                if (fn.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(nm.GetString()))
                    acc.Name.Append(nm.GetString());
                if (fn.TryGetProperty("arguments", out var ar) && ar.ValueKind == JsonValueKind.String)
                    acc.Args.Append(ar.GetString());
            }
        }
    }

    private sealed class ToolCallAccumulator
    {
        public string Id = "";
        public StringBuilder Name = new();
        public StringBuilder Args = new();
    }
}
