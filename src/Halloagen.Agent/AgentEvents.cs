using Halloagen.Core;

namespace Halloagen.Agent;

public enum ApprovalDecision { Approved, Denied, CancelTask }

/// <summary>Describes a gated action awaiting the user's decision in the UI.</summary>
public sealed class ApprovalRequest
{
    public required string ToolName { get; init; }
    public required string ArgumentsDisplay { get; init; }
    public required string Reason { get; init; }
}

/// <summary>UI-facing event sink implemented by the app (and by fakes in tests).</summary>
public interface IAgentEventBus
{
    void OnStatus(TaskRecord task);
    void OnStep(StepRecord step);
    /// <summary>Streaming text delta of the assistant's answer.</summary>
    void OnAssistantDelta(string delta);
    /// <summary>Final answer text of the task.</summary>
    void OnFinalText(string text);
    Task<ApprovalDecision> RequestApprovalAsync(ApprovalRequest request, CancellationToken ct);
    void OnLog(LogLevel level, string message);
}

/// <summary>Silent event bus for tests and headless runs.</summary>
public sealed class NullEventBus : IAgentEventBus
{
    public static readonly NullEventBus Instance = new();
    public void OnStatus(TaskRecord task) { }
    public void OnStep(StepRecord step) { }
    public void OnAssistantDelta(string delta) { }
    public void OnFinalText(string text) { }
    public Task<ApprovalDecision> RequestApprovalAsync(ApprovalRequest request, CancellationToken ct) =>
        Task.FromResult(ApprovalDecision.Denied);
    public void OnLog(LogLevel level, string message) { }
}

/// <summary>
/// Cooperative pause between engine steps. The engine checks before every step; a task can be
/// paused, resumed and cancelled at any time without leaving the computer in a broken state.
/// </summary>
public sealed class PauseGate
{
    private volatile bool _paused;
    private TaskCompletionSource _resumed = NewTcs();

    private static TaskCompletionSource NewTcs() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool IsPaused => _paused;

    public void Pause()
    {
        _paused = true;
        _resumed = NewTcs();
    }

    public void Resume()
    {
        _paused = false;
        _resumed.TrySetResult();
    }

    public async Task WaitIfPausedAsync(CancellationToken ct)
    {
        while (_paused)
        {
            await _resumed.Task.WaitAsync(ct).ConfigureAwait(false);
        }
    }
}
