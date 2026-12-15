using System.Text.Json;
using Halloagen.Agent;
using Halloagen.AI;
using Halloagen.Core;
using Halloagen.Security;

namespace Halloagen.Agent.Tests;

internal sealed class FakeAgentProvider : IAIProvider
{
    public Queue<ChatResponse> Scripted { get; } = new();
    public List<ChatRequest> Requests { get; } = new();
    public ModelCapabilities Capabilities { get; set; } = new() { Tools = true, Streaming = false };
    public string? FailNextRequest { get; set; }

    public ProviderConfig Config { get; } = new()
    {
        Id = "p1",
        TemplateId = "openai",
        DisplayName = "Fake",
        Kind = ProviderKind.OpenAiCompatible,
        BaseUrl = "https://fake/v1",
        ApiKeySlot = "slot",
        CreatedUtc = DateTime.UtcNow,
        UpdatedUtc = DateTime.UtcNow,
    };

    public Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ModelInfo>>(new[] { new ModelInfo("fake-model", "fake-model", Capabilities) });

    public Task<ConnectionTestResult> ValidateConnectionAsync(CancellationToken ct) =>
        Task.FromResult(ConnectionTestResult.Success("ok", 1, new[] { "fake-model" }));

    public ModelCapabilities GetCapabilities(string modelId) => Capabilities;

    public Task<ChatResponse> SendChatAsync(ChatRequest request, IStreamObserver? observer, CancellationToken ct)
    {
        if (FailNextRequest is not null)
        {
            var failure = FailNextRequest;
            FailNextRequest = null;
            throw new Halloagen.Providers.ProviderException(Halloagen.Providers.ProviderError.Authentication, failure);
        }
        Requests.Add(request);
        var next = Scripted.Count > 0 ? Scripted.Dequeue() : new ChatResponse { Text = "(no script)" };
        foreach (var delta in (next.Text ?? "").Chunk(4))
            observer?.OnTextDelta(new string(delta));
        return Task.FromResult(next);
    }
}

internal sealed class FakeTool : IAgentTool
{
    public string Name { get; init; } = "test.tool";
    public string Description => "A test tool";
    public PermissionCategory Category { get; set; } = PermissionCategory.FileSystem;
    public ToolRisk Risk { get; set; } = ToolRisk.Low;
    public string ParametersJsonSchema { get; set; } = Schema.Object(
        new SchemaProp("path", "string", true, "the path"),
        new SchemaProp("count", "integer", false, "a number"));

    public List<JsonElement> Calls { get; } = new();
    public string? NextResult { get; set; }
    public int DelayMs { get; set; }

    public Task<ToolResult> ExecuteAsync(JsonElement args, ToolContext ctx)
    {
        if (DelayMs > 0)
            Task.Delay(DelayMs, ctx.CancellationToken).GetAwaiter().GetResult(); // throws on cancel
        Calls.Add(JsonDocument.Parse(args.GetRawText()).RootElement.Clone());
        return Task.FromResult(ToolResult.OkText(NextResult ?? "tool ran fine"));
    }
}

internal sealed class MemoryStores : ITaskStore, IConversationStore, IUsageStore
{
    public List<TaskRecord> Tasks { get; } = new();
    public List<StepRecord> Steps { get; } = new();
    public List<MessageRecord> Messages { get; } = new();
    public List<UsageRecord> Usage { get; } = new();

    public TaskRecord Create(TaskRecord record) { Tasks.Add(record); return record; }
    public void Update(TaskRecord record) { }
    public void AddStep(StepRecord step) { Steps.Add(step); }
    public void UpdateStep(StepRecord step) { }
    public TaskRecord? GetTask(string taskId) => Tasks.FirstOrDefault(t => t.Id == taskId);
    public IReadOnlyList<StepRecord> GetSteps(string taskId) => Steps.Where(s => s.TaskId == taskId).ToList();
    public IReadOnlyList<TaskRecord> ListRecent(int limit = 50) => Tasks.Take(limit).ToList();
    public Result DeleteAllTasks() { Tasks.Clear(); return Result.Success(); }

    public ConversationRecord CreateConversation(string title) => new() { Id = "c1", Title = title, CreatedUtc = DateTime.UtcNow, UpdatedUtc = DateTime.UtcNow };
    public ConversationRecord? Get(string id) => null;
    public IReadOnlyList<ConversationRecord> ListConversations(int limit = 100) => Array.Empty<ConversationRecord>();
    public void UpdateTimestamp(string conversationId) { }
    public void AddMessage(MessageRecord message) { Messages.Add(message); }
    public IReadOnlyList<MessageRecord> GetMessages(string conversationId) => Messages;
    public Result DeleteConversation(string conversationId) => Result.Success();
    public Result DeleteAllConversations() => Result.Success();

    public void Add(UsageRecord record) { Usage.Add(record); }
    public (long, long) TotalsThisMonth() => (0, 0);
    public IReadOnlyList<UsageRecord> RecentUsage(int limit = 100) => Usage;
}

internal sealed class ScriptedEventBus : IAgentEventBus
{
    public List<string> Log { get; } = new();
    public List<StepRecord> Steps { get; } = new();
    public List<string> Deltas { get; } = new();
    public Func<ApprovalRequest, CancellationToken, Task<ApprovalDecision>>? Approver { get; set; }
    public string? FinalText { get; private set; }

    public void OnStatus(TaskRecord task) => Log.Add($"status:{task.Status}");
    public void OnStep(StepRecord step) { Steps.Add(step); Log.Add($"step:{step.Title}:{step.Status}"); }
    public void OnAssistantDelta(string delta) => Deltas.Add(delta);
    public void OnFinalText(string text) => FinalText = text;
    public Task<ApprovalDecision> RequestApprovalAsync(ApprovalRequest request, CancellationToken ct)
        => Approver is null ? Task.FromResult(ApprovalDecision.Denied) : Approver(request, ct);
    public void OnLog(LogLevel level, string message) => Log.Add($"log:{message}");
}
