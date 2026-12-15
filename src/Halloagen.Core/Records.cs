namespace Halloagen.Core;

public sealed class ConversationRecord
{
    public required string Id { get; set; }
    public string Title { get; set; } = "New conversation";
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class MessageRecord
{
    public required string Id { get; set; }
    public required string ConversationId { get; set; }
    public required ChatRole Role { get; set; }
    public string Content { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
    /// <summary>Optional metadata (usage, tool name, images count) stored as JSON.</summary>
    public string? MetaJson { get; set; }
}

public sealed class TaskRecord
{
    public required string Id { get; set; }
    public string Title { get; set; } = "";
    public string Goal { get; set; } = "";
    public TaskStatus Status { get; set; } = TaskStatus.Created;
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public string? ResultSummary { get; set; }
}

public sealed class StepRecord
{
    public required string Id { get; set; }
    public required string TaskId { get; set; }
    public int Seq { get; set; }
    /// <summary>"plan" | "tool" | "answer" | "approval" | "error".</summary>
    public string Kind { get; set; } = "tool";
    public string Title { get; set; } = "";
    public string? DetailJson { get; set; }
    public StepStatus Status { get; set; } = StepStatus.Pending;
    public DateTime? StartedUtc { get; set; }
    public DateTime? FinishedUtc { get; set; }
    public string? ResultSummary { get; set; }
}

public sealed class UsageRecord
{
    public long Id { get; set; }
    public DateTime TsUtc { get; set; }
    public string ProviderId { get; set; } = "";
    public string Model { get; set; } = "";
    public long PromptTokens { get; set; }
    public long CompletionTokens { get; set; }
    /// <summary>"chat" | "task" | "vision" | "test".</summary>
    public string Kind { get; set; } = "chat";
}

public sealed class ActivityRecord
{
    public long Id { get; set; }
    public DateTime TsUtc { get; set; }
    public LogLevel Level { get; set; }
    public string Category { get; set; } = "";
    public string Message { get; set; } = "";
}
