namespace Halloagen.Core;

/// <summary>How much control the assistant has over the computer.</summary>
public enum ExecutionMode
{
    /// <summary>Look and answer only. No tool that can change anything on the computer is executed.</summary>
    Observe,
    /// <summary>Permitted actions run, but risky or sensitive actions require explicit user approval.</summary>
    Assisted,
    /// <summary>A pre-approved sequence of low-risk actions may run uninterrupted; anything risky still asks first.</summary>
    Autonomous
}

/// <summary>Permission categories shown on the Permissions page.</summary>
public enum PermissionCategory
{
    Screen,
    Input,        // keyboard + mouse
    FileSystem,
    Browser,
    Applications,
    Voice,
    Sensitive
}

/// <summary>Risk classification of an individual tool.</summary>
public enum ToolRisk
{
    /// <summary>Read-only or trivially reversible.</summary>
    Low,
    /// <summary>Changes state on the computer (typing, launching apps, moving files).</summary>
    Medium,
    /// <summary>Can destroy data.</summary>
    Destructive,
    /// <summary>Irreversible or security-relevant; always requires confirmation.</summary>
    Sensitive
}

public enum TaskStatus { Created, Running, AwaitingApproval, Paused, Completed, Failed, Cancelled }

public enum StepStatus { Pending, Running, Completed, Failed, Skipped, Cancelled }

public enum ChatRole { System, User, Assistant, Tool }

public enum LogLevel { Debug, Info, Warn, Error }

public enum ScreenshotFormat { Png, Jpeg }

public enum ThemePreference { Dark, Light }

/// <summary>The three configurable AI roles.</summary>
public enum ModelRole { Planner, Vision, Lightweight }
