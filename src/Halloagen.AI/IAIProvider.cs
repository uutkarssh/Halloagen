using Halloagen.Core;
namespace Halloagen.AI;

/// <summary>
/// A configured AI provider. Implementations live in Halloagen.Providers.
/// The app never assumes a model supports every feature: capabilities are detected per model.
/// </summary>
public interface IAIProvider
{
    ProviderConfig Config { get; }

    /// <summary>Lists model ids known to the provider (requires a working connection).</summary>
    Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct);

    /// <summary>Cheapest call that proves key + endpoint + one model id are usable.</summary>
    Task<ConnectionTestResult> ValidateConnectionAsync(CancellationToken ct);

    /// <summary>Best-effort capability detection for a model id.</summary>
    ModelCapabilities GetCapabilities(string modelId);

    /// <summary>
    /// Sends a chat request. When <paramref name="observer"/> is provided and the provider supports
    /// streaming, text deltas are forwarded as they arrive and the aggregated response is returned.
    /// </summary>
    Task<ChatResponse> SendChatAsync(ChatRequest request, IStreamObserver? observer, CancellationToken ct);
}
