using TaskStatus = Halloagen.Core.TaskStatus;
using System.Text.Json;
using Halloagen.AI;
using Halloagen.Core;
using Halloagen.Security;
using Halloagen.Providers;
using System.Linq;

namespace Halloagen.Agent;

public sealed record TaskRunResult(bool Ok, bool Cancelled, string Message, TaskRecord Task);

/// <summary>
/// The controlled execution pipeline:
/// user request -> planner model -> structured tool call -> validation -> permission gate ->
/// (approval) -> tool execution -> result verification -> next step or final answer.
/// The model never executes anything directly; every action passes through the registry and the
/// permission gate, and the loop can be paused, resumed or cancelled between any two steps.
/// </summary>
public sealed class AgentEngine
{
    private readonly ToolRegistry _tools;
    private readonly PermissionService _permissions;   // Security
    private readonly ModelRouter _router;
    private readonly ITaskStore _tasks;
    private readonly IConversationStore _conversations;
    private readonly IUsageStore _usage;
    private readonly Func<AppSettings> _settings;
    private readonly ILogService _log;

    public AgentEngine(
        ToolRegistry tools,
        PermissionService permissions,
        ModelRouter router,
        ITaskStore tasks,
        IConversationStore conversations,
        IUsageStore usage,
        Func<AppSettings> settings,
        ILogService log)
    {
        _tools = tools;
        _permissions = permissions;
        _router = router;
        _tasks = tasks;
        _conversations = conversations;
        _usage = usage;
        _settings = settings;
        _log = log;
    }

    public async Task<TaskRunResult> RunTaskAsync(string goal, IAgentEventBus events, CancellationToken ct, PauseGate? pause = null, string? conversationId = null)
    {
        Guard.NotNullOrWhiteSpace(goal, nameof(goal));
        pause ??= new PauseGate();

        var planner = _router.Resolve(ModelRole.Planner, goal);
        if (!planner.Ok)
        {
            var failedTask = _tasks.Create(new TaskRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                Title = TitleOf(goal),
                Goal = goal,
                Status = TaskStatus.Failed,
                CreatedUtc = DateTime.UtcNow,
                ResultSummary = planner.Error?.Message,
            });
            events.OnStatus(failedTask);
            return new TaskRunResult(false, false, planner.Error?.Message ?? "No model configured.", failedTask);
        }
        var resolved = planner.Value!;

        var task = _tasks.Create(new TaskRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = TitleOf(goal),
            Goal = goal,
            Status = TaskStatus.Running,
            CreatedUtc = DateTime.UtcNow,
        });
        events.OnStatus(task);
        events.OnLog(LogLevel.Info, $"Task '{task.Title}' started with planner {resolved.ModelId}.");

        var messages = new List<ChatMessage> { ChatMessage.User(goal) };
        var definitions = _tools.ToToolDefinitions();
        var systemPrompt = PlannerPrompts.System(DateTime.UtcNow, _permissions.CurrentMode, definitions.Count);
        var toolsEnabled = resolved.Capabilities.Tools;
        int stepSeq = 0;

        try
        {
            var maxSteps = Math.Max(1, _settings().MaxAgentSteps);
            for (int iteration = 1; iteration <= maxSteps; iteration++)
            {
                await WaitTurnAsync(task, pause, events, ct);

                var request = new ChatRequest
                {
                    Model = resolved.ModelId,
                    SystemPrompt = systemPrompt,
                    Messages = messages,
                    Tools = toolsEnabled ? definitions : null,
                    Stream = true,
                };

                ChatResponse response;
                var observer = new DeltaRelay(events);
                try
                {
                    response = await resolved.Provider.SendChatAsync(request, observer, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { throw; }
                catch (ProviderException ex)
                {
                    _log.Log(LogLevel.Warn, "agent", "Provider failed", ex);
                    return Finish(task, TaskStatus.Failed, ex.UserMessage, events, conversationId, goal, null);
                }

                if (response.Usage is { } u)
                    _usage.Add(new UsageRecord { TsUtc = DateTime.UtcNow, ProviderId = resolved.Provider.Config.Id, Model = resolved.ModelId, PromptTokens = u.PromptTokens, CompletionTokens = u.CompletionTokens, Kind = "task" });

                messages.Add(ChatMessage.Assistant(response.Text, response.ToolCalls, response.Usage));

                if (!response.HasToolCalls)
                {
                    var answer = toolsEnabled ? response.Text
                        : response.Text + (response.Text.EndsWith(".") ? "" : ".") + " (Note: the selected planner model does not advertise tool calling, so no computer actions were possible for this request.)";
                    return Finish(task, TaskStatus.Completed, answer, events, conversationId, goal, response.Usage);
                }

                foreach (var call in response.ToolCalls!)
                {
                    await WaitTurnAsync(task, pause, events, ct);
                    stepSeq++;
                    var step = new StepRecord
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        TaskId = task.Id,
                        Seq = stepSeq,
                        Kind = "tool",
                        Title = call.Name,
                        DetailJson = call.ArgumentsJson,
                        Status = StepStatus.Running,
                        StartedUtc = DateTime.UtcNow,
                    };
                    _tasks.AddStep(step);
                    events.OnStep(step);
                    events.OnLog(LogLevel.Info, $"Tool call {call.Name}({SummarizeArgs(call.ArgumentsJson)})");

                    var outcome = await ExecuteToolCallAsync(call, task, events, ct);

                    step.Status = outcome.Ok ? StepStatus.Completed : StepStatus.Failed;
                    step.FinishedUtc = DateTime.UtcNow;
                    step.ResultSummary = outcome.Summary;
                    _tasks.UpdateStep(step);
                    events.OnStep(step);

                    messages.Add(ChatMessage.Tool(call.Id, call.Name, outcome.Content));
                    if (outcome.Images is { Count: > 0 })
                        messages.Add(ChatMessage.User("[Screenshot from the previous tool result is attached.]", outcome.Images));
                }
            }

            var exhausted = $"Reached the maximum number of steps ({_settings().MaxAgentSteps}) without a final answer. The task was stopped safely; nothing is running in the background.";
            return Finish(task, TaskStatus.Failed, exhausted, events, conversationId, goal, null);
        }
        catch (OperationCanceledException)
        {
            return Finish(task, TaskStatus.Cancelled, "The task was cancelled. Execution stopped safely.", events, conversationId, goal, null);
        }
        catch (Exception ex)
        {
            _log.Log(LogLevel.Error, "agent", "Engine crashed", ex);
            return Finish(task, TaskStatus.Failed, "An unexpected error stopped the task. Details are in the activity log.", events, conversationId, goal, null);
        }
    }

    private async Task WaitTurnAsync(TaskRecord task, PauseGate pause, IAgentEventBus events, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (pause.IsPaused && task.Status != TaskStatus.Paused)
        {
            task.Status = TaskStatus.Paused;
            _tasks.Update(task);
            events.OnStatus(task);
            events.OnLog(LogLevel.Info, "Task paused.");
        }
        await pause.WaitIfPausedAsync(ct).ConfigureAwait(false);
        if (!pause.IsPaused && task.Status == TaskStatus.Paused)
        {
            task.Status = TaskStatus.Running;
            _tasks.Update(task);
            events.OnStatus(task);
            events.OnLog(LogLevel.Info, "Task resumed.");
        }
    }

    private sealed record ToolOutcome(bool Ok, string Content, List<ImageAttachment>? Images, string Summary);

    private async Task<ToolOutcome> ExecuteToolCallAsync(ToolCallRequest call, TaskRecord task, IAgentEventBus events, CancellationToken ct)
    {
        if (!_tools.TryGet(call.Name, out var tool))
            return new ToolOutcome(false,
                $"Error: unknown tool '{call.Name}'. Only call tools from the provided list.", null, "unknown tool");

        var validation = ToolArgumentValidator.Validate(call.ArgumentsJson, tool.ParametersJsonSchema);
        if (!validation.Ok)
            return new ToolOutcome(false,
                $"Error: invalid arguments for '{call.Name}': {validation.Error?.Message} Respond with corrected JSON arguments.", null, "invalid arguments");

        var decision = _permissions.Evaluate(tool.Category, tool.Risk, tool.Description);
        if (decision.Outcome == PermissionOutcome.Denied)
        {
            _log.Log(LogLevel.Warn, "permission", $"Denied {call.Name}: {decision.Reason}");
            events.OnLog(LogLevel.Warn, $"Permission denied for {call.Name}: {decision.Reason}");
            return new ToolOutcome(false,
                $"Permission denied: {decision.Reason} Tell the user which permission to enable on the Permissions page.", null, "denied");
        }

        if (decision.Outcome == PermissionOutcome.RequiresApproval)
        {
            task.Status = TaskStatus.AwaitingApproval;
            _tasks.Update(task);
            events.OnStatus(task);
            events.OnLog(LogLevel.Warn, $"Approval required for {call.Name}.");

            var approval = await events.RequestApprovalAsync(new ApprovalRequest
            {
                ToolName = call.Name,
                ArgumentsDisplay = Jsonx.Pretty(call.ArgumentsJson),
                Reason = decision.Reason,
            }, ct).ConfigureAwait(false);

            task.Status = TaskStatus.Running;
            _tasks.Update(task);
            events.OnStatus(task);

            if (approval == ApprovalDecision.Denied)
                return new ToolOutcome(false, "The user declined this action. Do not retry it; explain what you need from them or continue.", null, "user declined");
            if (approval == ApprovalDecision.CancelTask)
                throw new OperationCanceledException("User cancelled the task from the approval dialog.", ct);
        }

        var ctx = new ToolContext { CancellationToken = ct, Log = _log, Settings = _settings() };
        try
        {
            using var argsDoc = JsonDocument.Parse(call.ArgumentsJson is { Length: > 0 } ? call.ArgumentsJson : "{}");
            var result = await tool.ExecuteAsync(argsDoc.RootElement.Clone(), ctx).ConfigureAwait(false);
            return new ToolOutcome(
                result.Ok,
                result.Ok ? result.Output : $"Error executing '{call.Name}': {result.Error}",
                result.Images,
                result.Ok ? Summarize(result.Output) : "failed");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _log.Log(LogLevel.Error, "tool", $"Tool {call.Name} failed", ex);
            return new ToolOutcome(false, $"Error executing '{call.Name}': {ex.Message}", null, "exception");
        }
    }

    private TaskRunResult Finish(TaskRecord task, TaskStatus status, string message, IAgentEventBus events, string? conversationId, string goal, UsageInfo? usage)
    {
        task.Status = status;
        task.ResultSummary = message.Length > 4000 ? message[..4000] : message;
        _tasks.Update(task);
        events.OnStatus(task);
        events.OnFinalText(message);
        events.OnLog(LogLevel.Info, $"Task '{task.Title}' {status.ToString().ToLowerInvariant()}.");

        if (conversationId is not null)
        {
            try
            {
                _conversations.AddMessage(new MessageRecord { Id = Guid.NewGuid().ToString("N"), ConversationId = conversationId, Role = ChatRole.User, Content = goal, CreatedUtc = DateTime.UtcNow, MetaJson = Jsonx.Serialize(new TaskMeta { TaskId = task.Id }) });
                _conversations.AddMessage(new MessageRecord { Id = Guid.NewGuid().ToString("N"), ConversationId = conversationId, Role = ChatRole.Assistant, Content = task.ResultSummary ?? message, CreatedUtc = DateTime.UtcNow, MetaJson = usage is null ? null : Jsonx.Serialize(usage) });
            }
            catch (Exception ex) { _log.Log(LogLevel.Warn, "storage", "Failed to persist conversation", ex); }
        }
        return new TaskRunResult(status is Halloagen.Core.TaskStatus.Completed, status is Halloagen.Core.TaskStatus.Cancelled, message, task);
    }

    private sealed class TaskMeta { public string? TaskId { get; set; } }

    private static string TitleOf(string goal)
    {
        var clean = goal.Trim().ReplaceLineEndings(" ");
        return clean.Length <= 60 ? clean : clean[..57] + "...";
    }

    private static string SummarizeArgs(string json) => json.Length > 120 ? json[..117] + "..." : json;

    private static string Summarize(string output) => output.Length > 160 ? output[..157] + "..." : output;

    private sealed class DeltaRelay : IStreamObserver
    {
        private readonly IAgentEventBus _events;
        public DeltaRelay(IAgentEventBus events) => _events = events;
        public void OnTextDelta(string delta) => _events.OnAssistantDelta(delta);
    }
}
