using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Storage;

namespace Halloagen.App;

/// <summary>
/// The bridge between the UI and the agent engine: runs one task at a time, owns cancellation and
/// pause state, keeps the conversation persisted, and exposes marshaled events for the UI to render.
/// </summary>
public sealed class ChatController : IAgentEventBus, IDisposable
{
    private readonly AgentEngine _engine;
    private readonly IConversationStore _conversations;
    private readonly Func<AppSettings> _settings;
    private readonly ILogService _log;
    private readonly IVoiceService _voice;
    private readonly ProviderRuntime _providers;

    private CancellationTokenSource? _cts;
    private ConversationRecord? _conversation;

    public event Action<string>? AssistantDelta;
    public event Action<string>? FinalText;
    public event Action<TaskRecord>? TaskUpdated;
    public event Action<StepRecord>? StepUpdated;
    public event Action<string>? Activity;
    public event Func<ApprovalRequest, CancellationToken, Task<ApprovalDecision>>? ApprovalNeeded;
    public event Action? Started;
    public event Action<bool, string>? Finished;

    public PauseGate Pause { get; } = new();
    public bool IsBusy => _cts is not null;
    public string ConversationId => _conversation?.Id ?? "";

    public ChatController(AgentEngine engine, IConversationStore conversations, Func<AppSettings> settings, ILogService log, IVoiceService voice, ProviderRuntime providers)
    {
        _engine = engine;
        _conversations = conversations;
        _settings = settings;
        _log = log;
        _voice = voice;
        _providers = providers;
    }

    public void NewConversation()
    {
        if (IsBusy) Cancel(silent: true);
        _conversation = null;
    }

    public async Task SendAsync(string message)
    {
        if (IsBusy)
            throw new InvalidOperationException("A task is already running. Stop it first.");

        message = message.Trim();
        if (message.Length == 0) return;

        _conversation ??= _conversations.CreateConversation(TitleFrom(message));

        _cts = new CancellationTokenSource();
        Started?.Invoke();
        Activity?.Invoke("Task started.");

        try
        {
            var result = await _engine.RunTaskAsync(message, this, _cts.Token, Pause, _conversation.Id);
            Finished?.Invoke(result.Ok, result.Message);
        }
        catch (Exception ex)
        {
            _log.Log(LogLevel.Error, "chat", "Run loop crashed", ex);
            Finished?.Invoke(false, "An unexpected error stopped the task. Details are in the log.");
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
        }
    }

    public void Cancel(bool silent = false)
    {
        if (_cts is null) return;
        try { _cts.Cancel(); } catch { /* ignore */ }
        if (!silent) Activity?.Invoke("Task cancelled by the user.");
    }

    public void PauseTask()
    {
        Pause.Pause();
        Activity?.Invoke("Task paused.");
    }

    public void ResumeTask()
    {
        Pause.Resume();
        Activity?.Invoke("Task resumed.");
    }

    // ---------- IAgentEventBus ----------

    public void OnStatus(TaskRecord task)
    {
        _log.Log(LogLevel.Info, "task", $"Task {task.Status}: {task.Title}");
        TaskUpdated?.Invoke(task);
    }

    public void OnStep(StepRecord step) => StepUpdated?.Invoke(step);

    public void OnAssistantDelta(string delta) => AssistantDelta?.Invoke(delta);

    public void OnFinalText(string text)
    {
        if (_settings().SpeakResponses && _voice.IsAvailable)
        {
            try { _voice.SpeakAsync(text, CancellationToken.None); } catch { /* voice failures never break chat */ }
        }
        FinalText?.Invoke(text);
    }

    public async Task<ApprovalDecision> RequestApprovalAsync(ApprovalRequest request, CancellationToken ct)
    {
        var handler = ApprovalNeeded;
        if (handler is null) return ApprovalDecision.Denied;
        return await handler(request, ct);
    }

    public void OnLog(LogLevel level, string message) => Activity?.Invoke(message);

    public void Dispose()
    {
        Cancel(silent: true);
        _cts?.Dispose();
    }

    private static string TitleFrom(string message)
    {
        var clean = message.ReplaceLineEndings(" ").Trim();
        return clean.Length <= 48 ? clean : clean[..45] + "...";
    }
}
