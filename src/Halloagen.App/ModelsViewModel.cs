using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Halloagen.AI;
using Halloagen.Core;
using Halloagen.Providers;
using System.Linq;

namespace Halloagen.App;

public sealed record ProviderCardViewModel
{
    public required ProviderConfig Config { get; init; }
    public string KindLabel => Config.Kind switch
    {
        ProviderKind.Anthropic => "Anthropic API",
        ProviderKind.Gemini => "Google Gemini API",
        _ => "OpenAI-compatible"
    };
    public string Host => TryHost(Config.BaseUrl);
    public string CapabilitiesText
    {
        get
        {
            var caps = CapabilityHeuristics.Detect(Config.Kind, string.IsNullOrEmpty(Config.DefaultModel) ? "" : Config.DefaultModel);
            var parts = new List<string>();
            parts.Add(caps.Vision ? "vision: yes" : "vision: no");
            parts.Add(caps.Tools ? "tools: yes" : "tools: no");
            parts.Add(caps.Streaming ? "streaming: yes" : "streaming: no");
            return string.Join("  \u00b7  ", parts);
        }
    }

    private static string TryHost(string url)
    {
        try { return new Uri(url).Host; }
        catch { return url; }
    }
}

public sealed record ModelOptionViewModel(string Value, string Display)
{
    public override string ToString() => Display;
}

public partial class ModelsViewModel : ObservableObject
{
    private readonly AppServices _services;

    public ObservableCollection<ProviderCardViewModel> Providers { get; } = new();
    public ObservableCollection<ModelOptionViewModel> Options { get; } = new();

    [ObservableProperty]
    private string? _selectedPlanner;

    [ObservableProperty]
    private string? _selectedVision;

    [ObservableProperty]
    private string? _selectedLightweight;

    [ObservableProperty]
    private bool _autoRoute;

    public ModelsViewModel(AppServices services)
    {
        _services = services;
        Load();
    }

    public void Load()
    {
        Providers.Clear();
        foreach (var config in _services.Storage.List())
            Providers.Add(new ProviderCardViewModel { Config = config });

        Options.Clear();
        Options.Add(new ModelOptionViewModel("", "(not set)"));
        foreach (var config in _services.Storage.List())
        {
            var provider = _services.Providers.Resolve(config);
            var models = new List<string>();
            if (!string.IsNullOrEmpty(config.DefaultModel))
                models.Add(config.DefaultModel);
            models.AddRange(KnownModelHints(config).Where(m => !models.Contains(m)));
            foreach (var model in models)
                Options.Add(new ModelOptionViewModel($"{config.Id}::{model}", $"{config.DisplayName} \u00b7 {model}"));
        }

        var roles = _services.Settings.Roles;
        SelectedPlanner = KeyOf(roles.Planner);
        SelectedVision = KeyOf(roles.Vision);
        SelectedLightweight = KeyOf(roles.Lightweight);
        AutoRoute = roles.AutoRoute;
    }

    private static string KeyOf(RoleAssignment role) =>
        role.IsConfigured ? $"{role.ProviderId}::{role.ModelId}" : "";

    private static IEnumerable<string> KnownModelHints(ProviderConfig config)
    {
        // Offline hints so the combobox is useful before a "Fetch models" round-trip.
        return config.Kind switch
        {
            ProviderKind.Gemini => new[] { "gemini-2.0-flash", "gemini-2.5-flash", "gemini-2.5-pro" },
            ProviderKind.Anthropic => new[] { "claude-sonnet-4-20250514", "claude-3-5-sonnet-latest", "claude-3-5-haiku-latest" },
            _ => config.TemplateId switch
            {
                "zai-glm" => new[] { "glm-4.6", "glm-4.5", "glm-4-flash" },
                "openai" => new[] { "gpt-4.1", "gpt-4o", "gpt-4o-mini" },
                "deepseek" => new[] { "deepseek-chat", "deepseek-reasoner" },
                "openrouter" => new[] { "openai/gpt-4o-mini", "anthropic/claude-3.5-sonnet" },
                "ollama" => new[] { "llama3.2", "qwen2.5" },
                _ => Array.Empty<string>()
            }
        };
    }

    partial void OnSelectedPlannerChanged(string? value) => SaveRoles();
    partial void OnSelectedVisionChanged(string? value) => SaveRoles();
    partial void OnSelectedLightweightChanged(string? value) => SaveRoles();
    partial void OnAutoRouteChanged(bool value) => SaveRoles();

    private void SaveRoles()
    {
        var roles = _services.Settings.Roles;
        roles.Planner = Parse(SelectedPlanner);
        roles.Vision = Parse(SelectedVision);
        roles.Lightweight = Parse(SelectedLightweight);
        roles.AutoRoute = AutoRoute;
        _services.SaveSettings();
    }

    private static RoleAssignment Parse(string? key)
    {
        if (string.IsNullOrEmpty(key) || !key.Contains("::")) return RoleAssignment.None;
        var parts = key.Split("::", 2);
        return new RoleAssignment(parts[0], parts[1]);
    }
}
