using Halloagen.Core;
using System.Linq;
namespace Halloagen.AI;

/// <summary>
/// Best-effort capability detection by model id naming conventions. Results are presented to the user
/// as assumptions to be verified with "Test connection"; unknown models get conservative defaults.
/// </summary>
public static class CapabilityHeuristics
{
    public static ModelCapabilities Detect(ProviderKind kind, string modelId)
    {
        var id = modelId.ToLowerInvariant();
        bool vision = HasVision(id);
        bool tools = HasTools(id);
        var notes = new List<string>();
        if (!vision) notes.Add("Vision not detected by name; verify with the provider's docs.");
        if (!tools) notes.Add("Tool calling not detected by name; this model cannot drive the task engine.");
        return new ModelCapabilities
        {
            Vision = vision,
            Tools = tools,
            Streaming = true, // all three implemented protocols support SSE
            ContextTokens = ContextOf(id),
            Notes = notes.ToArray(),
        };
    }

    private static bool HasVision(string id) => id switch
    {
        _ when id.Contains("gpt-4o") || id.Contains("gpt-4.1") || id.Contains("gpt-4-turbo") || id.Contains("chatgpt-4o") => true,
        _ when id.Contains("o1") && id.Contains("vision") => true,
        _ when id.Contains("claude") => true,             // Claude 3+ families accept images
        _ when id.StartsWith("gemini") => true,           // Gemini families are multimodal
        _ when id.Contains("vision") || id.Contains("vl") || id.Contains("llava") || id.Contains("qwen2.5-vl") => true,
        _ when id.Contains("glm-4v") || id.Contains("glm-4.5v") || id.Contains("glm-4.1v") => true, // GLM vision variants
        _ => false,
    };

    private static bool HasTools(string id) => id switch
    {
        _ when id.StartsWith("gpt-4") || id.StartsWith("gpt-5") || id.Contains("gpt-4o") || id.Contains("gpt-4.1") || id.Contains("o1") || id.Contains("o3") || id.Contains("o4") => true,
        _ when id.Contains("claude") => true,
        _ when id.StartsWith("gemini") => true,
        _ when id.StartsWith("glm-4") || id.Contains("glm-4.5") || id.Contains("glm-4.6") => true, // GLM 4+ supports tool calling
        _ when id.Contains("deepseek") => true,           // DeepSeek chat models expose function calling
        _ when id.Contains("llama3.1") || id.Contains("llama3.2") || id.Contains("llama3.3") || id.Contains("qwen2.5") || id.Contains("qwen3") => true,
        _ => false,
    };

    private static long? ContextOf(string id) => id switch
    {
        _ when id.Contains("gpt-4o-mini") => 128_000,
        _ when id.Contains("gpt-4o") || id.Contains("gpt-4.1") => 128_000,
        _ when id.Contains("claude") => 200_000,
        _ when id.StartsWith("gemini") => 1_000_000,
        _ when id.Contains("deepseek") => 64_000,
        _ => null,
    };
}
