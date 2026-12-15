using Halloagen.Core;
namespace Halloagen.Security;

/// <summary>
/// Secret storage contract. On Windows the implementation uses the Credential Manager
/// (advapi32 CredWrite/CredRead); tests use an in-memory fake.
/// Keys are referenced by "slot" names and never written to SQLite, logs or config files.
/// </summary>
public interface ISecretStore
{
    bool IsAvailable { get; }
    Result Save(string slot, string secret);
    string? Load(string slot);
    Result Delete(string slot);
    bool Exists(string slot);
}

public sealed class InMemorySecretStore : ISecretStore
{
    private readonly Dictionary<string, string> _secrets = new(StringComparer.Ordinal);
    public bool IsAvailable => true;

    public Result Save(string slot, string secret)
    {
        if (string.IsNullOrWhiteSpace(slot)) return Result.Failure("invalid-slot", "Slot name must not be empty.");
        if (string.IsNullOrEmpty(secret)) return Result.Failure("empty-secret", "Secret must not be empty.");
        _secrets[slot] = secret;
        return Result.Success();
    }

    public string? Load(string slot) => _secrets.TryGetValue(slot, out var s) ? s : null;
    public Result Delete(string slot) { _secrets.Remove(slot); return Result.Success(); }
    public bool Exists(string slot) => _secrets.ContainsKey(slot);
}
