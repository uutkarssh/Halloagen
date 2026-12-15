using Halloagen.Core;
using Halloagen.AI;
using Halloagen.Security;

namespace Halloagen.Providers;

/// <summary>Creates the right provider implementation for a stored ProviderConfig.</summary>
public static class ProviderFactory
{
    public static IAIProvider Create(ProviderConfig config, ISecretStore secrets, HttpClient? sharedClient = null)
    {
        if (sharedClient is not null)
        {
            return config.Kind switch
            {
                ProviderKind.Anthropic => new AnthropicProvider(config, secrets, sharedClient),
                ProviderKind.Gemini => new GeminiProvider(config, secrets, sharedClient),
                _ => new OpenAiCompatibleProvider(config, secrets, sharedClient),
            };
        }

        return config.Kind switch
        {
            ProviderKind.Anthropic => new AnthropicProvider(config, secrets),
            ProviderKind.Gemini => new GeminiProvider(config, secrets),
            _ => new OpenAiCompatibleProvider(config, secrets),
        };
    }
}
