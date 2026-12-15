namespace Halloagen.Core;

public sealed class PermissionSettings
{
    public bool ScreenAccess { get; set; } = true;
    public bool InputControl { get; set; } = false;      // keyboard + mouse control off by default
    public bool FileSystemAccess { get; set; } = true;
    public bool BrowserAccess { get; set; } = true;
    public bool ApplicationLaunch { get; set; } = true;
    public bool VoiceAccess { get; set; } = false;
    /// <summary>Extra guard: always ask before destructive/sensitive actions, even in Autonomous mode.</summary>
    public bool AlwaysConfirmSensitive { get; set; } = true;

    public bool IsEnabled(PermissionCategory category) => category switch
    {
        PermissionCategory.Screen => ScreenAccess,
        PermissionCategory.Input => InputControl,
        PermissionCategory.FileSystem => FileSystemAccess,
        PermissionCategory.Browser => BrowserAccess,
        PermissionCategory.Applications => ApplicationLaunch,
        PermissionCategory.Voice => VoiceAccess,
        PermissionCategory.Sensitive => true, // gate, not a toggle
        _ => false
    };
}

/// <summary>Application settings persisted as JSON in the settings table.</summary>
public sealed class AppSettings
{
    public ThemePreference Theme { get; set; } = ThemePreference.Dark;
    public ExecutionMode ExecutionMode { get; set; } = ExecutionMode.Assisted;
    public PermissionSettings Permissions { get; set; } = new();
    public bool LaunchAtLogin { get; set; }
    public bool EnableVoiceInput { get; set; }          // microphone off by default
    public bool SpeakResponses { get; set; }
    public bool EnableFloatingAssistant { get; set; }
    public bool EnableAnimations { get; set; } = true;
    public ScreenshotFormat ScreenshotFormat { get; set; } = ScreenshotFormat.Jpeg;
    public int ScreenshotMaxWidth { get; set; } = 1280;
    public int ScreenshotJpegQuality { get; set; } = 60;
    public int MaxAgentSteps { get; set; } = 25;
    public AiRoles Roles { get; set; } = new();
    /// <summary>0 disables the soft budget warning.</summary>
    public long MonthlyTokenBudget { get; set; }
    public bool DiagnosticLogging { get; set; }
    /// <summary>Agreement shown once before a first task runs in a control mode.</summary>
    public bool SafetyNoticeAccepted { get; set; }
}
