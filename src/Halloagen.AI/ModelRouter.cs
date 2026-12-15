using Halloagen.Core;
using System.Text.RegularExpressions;
using System.Linq;
namespace Halloagen.AI;

/// <summary>
/// Resolves the three AI roles (Planner / Vision / Lightweight) to concrete provider+model pairs.
/// Falls back to the planner when a role is not explicitly configured, and clearly reports gaps
/// instead of silently sending data to an unintended provider.
/// </summary>
public sealed class ModelRouter
{
    private readonly Func<IReadOnlyList<ProviderConfig>> _configs;
    private readonly Func<ProviderConfig, IAIProvider> _factory;
    private readonly Func<AiRoles> _roles;

    public ModelRouter(Func<IReadOnlyList<ProviderConfig>> configs, Func<ProviderConfig, IAIProvider> factory, Func<AiRoles> roles)
    {
        _configs = configs;
        _factory = factory;
        _roles = roles;
    }

    public sealed record ResolvedModel(IAIProvider Provider, string ModelId, ModelCapabilities Capabilities);

    /// <summary>Resolve a role for an incoming user message. Returns failure with a user-facing reason when unconfigured.</summary>
    public Result<ResolvedModel> Resolve(ModelRole role, string? userMessage = null)
    {
        var roles = _roles();

        if (role == ModelRole.Planner && roles.AutoRoute && roles.Lightweight.IsConfigured &&
            !string.IsNullOrEmpty(userMessage) && userMessage.Length <= 160 && !LooksLikeTask(userMessage))
        {
            // Opt-in optimization only: the user explicitly enabled auto-routing.
            var light = Bind(roles.Lightweight, "Lightweight model (auto-routing for short questions)");
            if (light.Ok) return light;
        }

        var assignment = role switch
        {
            ModelRole.Vision when roles.Vision.IsConfigured => roles.Vision,
            ModelRole.Vision => null,
            ModelRole.Lightweight when roles.Lightweight.IsConfigured => roles.Lightweight,
            _ when roles.Planner.IsConfigured => roles.Planner,
            _ => null
        };

        if (assignment is null && role == ModelRole.Vision)
            return Result<ResolvedModel>.Failure("no-vision-model",
                "No vision model is configured. Screen understanding needs one: assign a vision-capable model on the Models page.");

        if (assignment is null)
            return Result<ResolvedModel>.Failure("no-model",
                "No AI model is configured yet. Add a provider and assign a planner model on the Models page.");

        return Bind(assignment, role.ToString());
    }

    private Result<ResolvedModel> Bind(RoleAssignment assignment, string purpose)
    {
        var config = _configs().FirstOrDefault(p => p.Id == assignment.ProviderId);
        if (config is null)
            return Result<ResolvedModel>.Failure("provider-missing",
                $"The provider configured for {purpose} no longer exists. Re-assign it on the Models page.");

        var provider = _factory(config);
        var caps = provider.GetCapabilities(assignment.ModelId!);
        return Result<ResolvedModel>.Success(new ResolvedModel(provider, assignment.ModelId!, caps));
    }

    /// <summary>Rough heuristic used by auto-routing only; the planner always re-receives the full message.</summary>
    private static bool LooksLikeTask(string message) =>
        message.Contains(" and ", StringComparison.OrdinalIgnoreCase) ||
        Regex.IsMatch(message, @"\b(open|find|search|delete|move|rename|create|write|save|download|click|type|copy|clean|organize|summar\w+|read)\b", RegexOptions.IgnoreCase);
}
