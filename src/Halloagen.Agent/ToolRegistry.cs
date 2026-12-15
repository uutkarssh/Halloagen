using Halloagen.AI;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.Agent;

/// <summary>Registry of executable tools; the single source for tool definitions sent to models.</summary>
public sealed class ToolRegistry
{
    private readonly Dictionary<string, IAgentTool> _tools = new(StringComparer.OrdinalIgnoreCase);

    public void Register(IAgentTool tool)
    {
        Guard.NotNullOrWhiteSpace(tool.Name, nameof(tool.Name));
        _tools[tool.Name] = tool;
    }

    public bool TryGet(string name, out IAgentTool tool) => _tools.TryGetValue(name, out tool!);

    public IReadOnlyList<IAgentTool> All => _tools.Values.ToList();

    public IReadOnlyList<ToolDefinition> ToToolDefinitions() =>
        _tools.Values.OrderBy(t => t.Name)
            .Select(t => new ToolDefinition { Name = t.Name, Description = t.Description, ParametersJsonSchema = t.ParametersJsonSchema })
            .ToList();
}
