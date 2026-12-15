using System.Diagnostics;
using Halloagen.AI;
using Halloagen.Core;

namespace Halloagen.App;

/// <summary>
/// Resolves and caches IAIProvider instances for stored configs. Provider objects hold an HttpClient
/// and are therefore cached per config version; edits invalidate the entry.
/// </summary>
public sealed class ProviderRuntime
{
    private readonly IProviderStore _store;
    private readonly Security.ISecretStore _secrets;
    private readonly Dictionary<string, (DateTime UpdatedUtc, IAIProvider Provider)> _cache = new();

    public ProviderRuntime(IProviderStore store, Security.ISecretStore secrets)
    {
        _store = store;
        _secrets = secrets;
    }

    public IAIProvider Resolve(ProviderConfig config)
    {
        if (_cache.TryGetValue(config.Id, out var hit) && hit.UpdatedUtc == config.UpdatedUtc)
            return hit.Provider;

        var provider = Providers.ProviderFactory.Create(config, _secrets);
        _cache[config.Id] = (config.UpdatedUtc, provider);
        return provider;
    }

    public void Invalidate(string providerId) => _cache.Remove(providerId);

    public void InvalidateAll() => _cache.Clear();
}
