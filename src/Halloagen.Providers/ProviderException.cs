using Halloagen.Core;
namespace Halloagen.Providers;

public enum ProviderError
{
    Network,
    MissingApiKey,
    Authentication,
    RateLimited,
    InvalidModel,
    ContextTooLong,
    Server,
    BadResponse,
}

/// <summary>
/// Carries a machine-readable kind and a user-facing message. Internal details stay out of the UI;
/// the original provider payload is logged (secret-redacted) by the caller when diagnostics are on.
/// </summary>
public sealed class ProviderException : Exception
{
    public ProviderError Kind { get; }
    /// <summary>Safe to show directly in the UI.</summary>
    public string UserMessage { get; }

    public ProviderException(ProviderError kind, string userMessage, Exception? inner = null)
        : base(userMessage, inner)
    {
        Kind = kind;
        UserMessage = userMessage;
    }

    public static ProviderException Cancelled() => new(ProviderError.Network, "The request was cancelled.");
}
