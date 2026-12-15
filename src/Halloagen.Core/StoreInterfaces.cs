namespace Halloagen.Core;

/// <summary>
/// Persistence contracts implemented by Halloagen.Storage (SQLite). Keeping the contracts in Core
/// lets the agent engine and all unit tests run against in-memory fakes on any OS.
/// All operations are synchronous on purpose: the database is local and fast.
/// </summary>
public interface ISettingsStore
{
    AppSettings Load();
    Result Save(AppSettings settings);
}

public interface IProviderStore
{
    IReadOnlyList<ProviderConfig> List();
    Result Save(ProviderConfig config);
    Result Remove(string providerId);
    ProviderConfig? GetProvider(string providerId);
}

public interface IConversationStore
{
    ConversationRecord CreateConversation(string title);
    ConversationRecord? Get(string conversationId);
    IReadOnlyList<ConversationRecord> ListConversations(int limit = 100);
    void UpdateTimestamp(string conversationId);
    void AddMessage(MessageRecord message);
    IReadOnlyList<MessageRecord> GetMessages(string conversationId);
    Result DeleteConversation(string conversationId);
    Result DeleteAllConversations();
}

public interface ITaskStore
{
    TaskRecord Create(TaskRecord record);
    void Update(TaskRecord record);
    void AddStep(StepRecord step);
    void UpdateStep(StepRecord step);
    TaskRecord? GetTask(string taskId);
    IReadOnlyList<StepRecord> GetSteps(string taskId);
    IReadOnlyList<TaskRecord> ListRecent(int limit = 50);
    Result DeleteAllTasks();
}

public interface IUsageStore
{
    void Add(UsageRecord record);
    (long prompt, long completion) TotalsThisMonth();
    IReadOnlyList<UsageRecord> RecentUsage(int limit = 100);
}

public interface IActivityLog
{
    void Append(LogLevel level, string category, string message);
    IReadOnlyList<ActivityRecord> RecentActivity(int limit = 100);
    Result Clear();
}
