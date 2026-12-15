using System.Linq;
namespace Halloagen.Core;

public enum ProviderKind { OpenAiCompatible, Anthropic, Gemini }

/// <summary>A known provider template shown on the Models page when adding a provider.</summary>
public sealed record ProviderTemplate(
    string Id,
    string DisplayName,
    ProviderKind Kind,
    string DefaultBaseUrl,
    string KeyPortalUrl,
    string Notes);

public static class ProviderCatalog
{
    public static readonly IReadOnlyList<ProviderTemplate> Templates = new[]
    {
        new ProviderTemplate("zai-glm", "Z.ai (GLM)", ProviderKind.OpenAiCompatible,
            "https://api.z.ai/api/paas/v4", "https://z.ai/manage-apikey",
            "GLM models through Z.ai's OpenAI-compatible chat completions endpoint. Create a key in the Z.ai API console."),
        new ProviderTemplate("openai", "OpenAI", ProviderKind.OpenAiCompatible,
            "https://api.openai.com/v1", "https://platform.openai.com/api-keys",
            "GPT models through the official OpenAI API."),
        new ProviderTemplate("anthropic", "Anthropic", ProviderKind.Anthropic,
            "https://api.anthropic.com", "https://console.anthropic.com/settings/keys",
            "Claude models through the native Anthropic Messages API."),
        new ProviderTemplate("gemini", "Google Gemini", ProviderKind.Gemini,
            "https://generativelanguage.googleapis.com", "https://aistudio.google.com/apikey",
            "Gemini models through Google's Generative Language API."),
        new ProviderTemplate("deepseek", "DeepSeek", ProviderKind.OpenAiCompatible,
            "https://api.deepseek.com/v1", "https://platform.deepseek.com/api_keys",
            "DeepSeek models through their OpenAI-compatible endpoint."),
        new ProviderTemplate("openrouter", "OpenRouter", ProviderKind.OpenAiCompatible,
            "https://openrouter.ai/api/v1", "https://openrouter.ai/keys",
            "Access many vendors' models through one OpenAI-compatible endpoint."),
        new ProviderTemplate("ollama", "Ollama (local)", ProviderKind.OpenAiCompatible,
            "http://localhost:11434/v1", "https://ollama.com",
            "Runs models on your own machine. Start Ollama, then keep the default endpoint; an API key is not required."),
        new ProviderTemplate("lmstudio", "LM Studio (local)", ProviderKind.OpenAiCompatible,
            "http://localhost:1234/v1", "https://lmstudio.ai",
            "LM Studio's local OpenAI-compatible server. No API key required."),
        new ProviderTemplate("custom", "Custom OpenAI-compatible", ProviderKind.OpenAiCompatible,
            "https://your-endpoint.example/v1", "",
            "Any server implementing the OpenAI Chat Completions API (vLLM, LiteLLM proxies, and others)."),
    };

    public static ProviderTemplate? Find(string? id) =>
        Templates.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
}

public sealed record ModelInfo(string Id, string? DisplayName, ModelCapabilities? Capabilities);

/// <summary>What a model is assumed to support. Detected by heuristic; verify with "Test connection".</summary>
public sealed record ModelCapabilities
{
    public bool Vision { get; init; }
    public bool Tools { get; init; }
    public bool Streaming { get; init; } = true;
    public long? ContextTokens { get; init; }
    public string[] Notes { get; init; } = Array.Empty<string>();
}

/// <summary>A user-configured provider instance (persisted in SQLite; the API key lives in Windows Credential Manager).</summary>
public sealed class ProviderConfig
{
    public required string Id { get; set; }
    /// <summary>ProviderTemplate.Id this was created from ("openai", "zai-glm", ...).</summary>
    public required string TemplateId { get; set; }
    public required string DisplayName { get; set; }
    public ProviderKind Kind { get; set; }
    public required string BaseUrl { get; set; }
    /// <summary>The Credential Manager target name holding the API key.</summary>
    public required string ApiKeySlot { get; set; }
    public string DefaultModel { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed record RoleAssignment(string? ProviderId, string? ModelId)
{
    public static readonly RoleAssignment None = new(null, null);
    public bool IsConfigured => ProviderId is not null && ModelId is not null;
    public override string ToString() => IsConfigured ? $"{ModelId}" : "(not set)";
}

/// <summary>The three AI roles the user can bind to specific provider+model pairs.</summary>
public sealed class AiRoles
{
    public RoleAssignment Planner { get; set; } = RoleAssignment.None;
    public RoleAssignment Vision { get; set; } = RoleAssignment.None;
    /// <summary>Optional cheap model used for simple questions when auto-routing is enabled.</summary>
    public RoleAssignment Lightweight { get; set; } = RoleAssignment.None;
    public bool AutoRoute { get; set; }
}
