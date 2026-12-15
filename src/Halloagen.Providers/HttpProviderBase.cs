using Halloagen.Core;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Halloagen.AI;
using Halloagen.Security;

namespace Halloagen.Providers;

/// <summary>
/// Shared HTTP plumbing for providers: key retrieval, timeouts, cancellation and mapping of
/// provider HTTP errors (401/403/429/5xx/400) to typed exceptions with user-facing messages.
/// </summary>
public abstract class HttpProviderBase : IAIProvider
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan StreamTimeout = TimeSpan.FromMinutes(20);

    protected readonly HttpClient Http;
    protected readonly ISecretStore Secrets;
    public ProviderConfig Config { get; }

    protected HttpProviderBase(ProviderConfig config, ISecretStore secrets, HttpClient? http = null)
    {
        Config = config;
        Secrets = secrets;
        Http = http ?? CreateDefaultClient();
    }

    private static HttpClient CreateDefaultClient()
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = System.Net.DecompressionMethods.All,
        };
        // No overall HttpClient timeout: streaming responses may legitimately take minutes.
        return new HttpClient(handler, disposeHandler: true) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
    }

    public abstract Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct);
    public abstract Task<ConnectionTestResult> ValidateConnectionAsync(CancellationToken ct);
    public abstract ModelCapabilities GetCapabilities(string modelId);
    public abstract Task<ChatResponse> SendChatAsync(ChatRequest request, IStreamObserver? observer, CancellationToken ct);

    /// <summary>Providers that need no key (local servers) override this.</summary>
    protected virtual bool RequiresApiKey => true;

    protected string GetApiKey()
    {
        var key = Secrets.Load(Config.ApiKeySlot);
        if (RequiresApiKey && string.IsNullOrWhiteSpace(key))
            throw new ProviderException(ProviderError.MissingApiKey,
                $"No API key stored for '{Config.DisplayName}'. Add one on the Models page.");
        return key ?? string.Empty;
    }

    protected static HttpRequestMessage JsonRequest(HttpMethod method, string url, JsonNode body, string apiKey)
    {
        var req = new HttpRequestMessage(method, url);
        req.Content = new StringContent(body.ToJsonString(Jsonx.Options), Encoding.UTF8, "application/json");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        return req;
    }

    /// <summary>Sends a request and returns the parsed JSON document of a non-streaming response.</summary>
    protected async Task<JsonDocument> SendJsonAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var resp = await SendAsync(request, ResponseMode.Complete, ct);
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync(ct);
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            throw new ProviderException(ProviderError.BadResponse,
                $"'{Config.DisplayName}' returned a response that could not be parsed.");
        }
    }

    protected enum ResponseMode { Complete, HeadersOnly }

    protected async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, ResponseMode mode, CancellationToken ct)
    {
        try
        {
            var completion = mode == ResponseMode.HeadersOnly
                ? HttpCompletionOption.ResponseHeadersRead
                : HttpCompletionOption.ResponseContentRead;
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(mode == ResponseMode.HeadersOnly ? StreamTimeout : RequestTimeout);
            var resp = await Http.SendAsync(request, completion, timeoutCts.Token);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await SafeReadBodyAsync(resp, ct);
                throw MapHttpError((int)resp.StatusCode, resp, body);
            }
            return resp;
        }
        catch (ProviderException) { throw; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (OperationCanceledException)
        {
            throw new ProviderException(ProviderError.Network,
                $"'{Config.DisplayName}' took too long to respond. Check your connection or try again.");
        }
        catch (HttpRequestException ex)
        {
            throw new ProviderException(ProviderError.Network,
                $"Could not reach '{Config.DisplayName}' ({Config.BaseUrl}). Verify the endpoint and your internet connection.", ex);
        }
    }

    protected ProviderException MapHttpError(int status, HttpResponseMessage resp, string body)
    {
        var providerMessage = ExtractErrorMessage(body);

        if (status == 401 || status == 403)
            return new ProviderException(ProviderError.Authentication,
                providerMessage ?? $"The API key was rejected by '{Config.DisplayName}' ({status}). Check the key on the Models page.");

        if (status == 429)
        {
            var retry = resp.Headers.RetryAfter?.Delta ?? resp.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow;
            var wait = retry is null ? "" : $" Retry after {(int)retry.Value.TotalSeconds}s.";
            return new ProviderException(ProviderError.RateLimited,
                $"'{Config.DisplayName}' is rate limiting this key ({status}).{wait} Wait a moment or lower the request frequency.");
        }

        if (status == 404)
            return new ProviderException(ProviderError.InvalidModel,
                providerMessage ?? $"'{Config.DisplayName}' returned 404. The model or endpoint is probably wrong.");

        if (status >= 500)
            return new ProviderException(ProviderError.Server,
                $"'{Config.DisplayName}' is having trouble on its side ({status}). Try again in a little while.");

        if (status == 400 || status == 422)
        {
            var msg = (providerMessage ?? body).ToLowerInvariant();
            if (msg.Contains("context") || msg.Contains("too long") || msg.Contains("too many tokens") || msg.Contains("maximum length"))
                return new ProviderException(ProviderError.ContextTooLong,
                    providerMessage ?? "The conversation grew beyond the model's context window. Start a new conversation or a shorter task.");
            if (msg.Contains("model") || msg.Contains("not found"))
                return new ProviderException(ProviderError.InvalidModel,
                    providerMessage ?? $"The model was rejected by '{Config.DisplayName}'. Pick a different model.");
            return new ProviderException(ProviderError.BadResponse,
                providerMessage ?? $"'{Config.DisplayName}' rejected the request ({status}).");
        }

        return new ProviderException(ProviderError.BadResponse,
            providerMessage ?? $"'{Config.DisplayName}' returned HTTP {status}.");
    }

    private static async Task<string> SafeReadBodyAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        try
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            return body.Length > 2000 ? body[..2000] : body;
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>Extracts a human message from the {"error":{...}} envelope used by OpenAI, Anthropic and Gemini.</summary>
    protected static string? ExtractErrorMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            // OpenAI / Gemini style: {"error": {"message": "..."}}
            if (root.TryGetProperty("error", out var err) && err.ValueKind == JsonValueKind.Object)
            {
                if (err.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                    return m.GetString() is { Length: > 0 } s ? s : null;
                if (err.ValueKind == JsonValueKind.String) return err.GetString();
            }
            // Anthropic style: {"type":"error","error":{"type":"...","message":"..."}}
            if (root.TryGetProperty("error", out var err2) && err2.ValueKind == JsonValueKind.Object &&
                err2.TryGetProperty("message", out var m2) && m2.ValueKind == JsonValueKind.String)
                return m2.GetString();
            if (root.TryGetProperty("message", out var plain) && plain.ValueKind == JsonValueKind.String)
                return plain.GetString();
        }
        catch (JsonException) { /* non-JSON body */ }
        return body.Length > 300 ? body[..300] : body;
    }

    protected void DisposeHttpClient()
    {
        try { Http.Dispose(); } catch { /* ignore */ }
    }
}
