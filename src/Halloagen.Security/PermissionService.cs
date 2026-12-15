using Halloagen.Core;
namespace Halloagen.Security;

public enum PermissionOutcome { Allowed, RequiresApproval, Denied }

public sealed record PermissionDecision(PermissionOutcome Outcome, string Reason)
{
    public static PermissionDecision Allow(string reason = "") => new(PermissionOutcome.Allowed, reason);
    public static PermissionDecision Approve(string reason) => new(PermissionOutcome.RequiresApproval, reason);
    public static PermissionDecision Deny(string reason) => new(PermissionOutcome.Denied, reason);
}

/// <summary>
/// The safety gate. Every tool invocation passes through here before execution.
/// The decision depends on the execution mode, the per-category toggles and the tool risk.
/// </summary>
public sealed class PermissionService
{
    private readonly Func<AppSettings> _settings;

    public PermissionService(Func<AppSettings> settings) => _settings = settings;

    public ExecutionMode CurrentMode => _settings().ExecutionMode;

    public bool IsCategoryEnabled(PermissionCategory category) => _settings().Permissions.IsEnabled(category);

    public PermissionDecision Evaluate(PermissionCategory category, ToolRisk risk, string toolDescription)
    {
        var settings = _settings();

        if (settings.ExecutionMode == ExecutionMode.Observe)
        {
            // In Observe mode the assistant may look at the screen and answer questions, nothing else.
            if (category == PermissionCategory.Screen && risk == ToolRisk.Low)
                return PermissionDecision.Allow();
            return PermissionDecision.Deny("Observe mode is active: the assistant can look at the screen and answer questions, but cannot control the computer. Change the mode on the Permissions page.");
        }

        if (category == PermissionCategory.Sensitive)
            return PermissionDecision.Approve("This action is classified as sensitive and always requires your approval.");

        if (!settings.Permissions.IsEnabled(category))
        {
            var label = category switch
            {
                PermissionCategory.Screen => "Screen access",
                PermissionCategory.Input => "Keyboard and mouse control",
                PermissionCategory.FileSystem => "File access",
                PermissionCategory.Browser => "Browser interaction",
                PermissionCategory.Applications => "Application launching",
                PermissionCategory.Voice => "Voice and microphone",
                _ => category.ToString()
            };
            return PermissionDecision.Deny($"'{label}' is disabled on the Permissions page.");
        }

        if (risk is ToolRisk.Destructive or ToolRisk.Sensitive)
        {
            if (settings.ExecutionMode == ExecutionMode.Autonomous && risk == ToolRisk.Destructive && !settings.Permissions.AlwaysConfirmSensitive)
                return PermissionDecision.Approve("This operation can destroy data; approval is requested even in Autonomous mode.");
            return PermissionDecision.Approve(DescribeWhy(risk));
        }

        if (settings.ExecutionMode == ExecutionMode.Assisted && risk >= ToolRisk.Medium)
            return PermissionDecision.Approve(DescribeWhy(risk));

        // Autonomous: low-risk actions in an approved sequence run uninterrupted.
        return PermissionDecision.Allow();
    }

    private static string DescribeWhy(ToolRisk risk) => risk switch
    {
        ToolRisk.Sensitive => "Sensitive operation: requires explicit approval before running.",
        ToolRisk.Destructive => "This operation can delete or overwrite data: requires approval.",
        _ => "This action changes state on your computer: approval is requested in Assisted mode."
    };
}
