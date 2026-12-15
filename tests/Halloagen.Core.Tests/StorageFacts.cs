using Halloagen.Core;
using Halloagen.Storage;
using Xunit;

namespace Halloagen.Core.Tests;

public class StorageServiceTests : IDisposable
{
    private readonly Database _db;
    private readonly StorageService _storage;

    public StorageServiceTests()
    {
        var path = Path.Combine(Path.GetTempPath(), $"halloagen-test-{Guid.NewGuid():N}.db");
        _db = new Database(path);
        _storage = new StorageService(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public void SettingsRoundTrip()
    {
        var loaded = _storage.Load();
        loaded.ExecutionMode = ExecutionMode.Autonomous;
        loaded.MonthlyTokenBudget = 12345;
        Assert.True(_storage.Save(loaded).Ok);

        var reloaded = _storage.Load();
        Assert.Equal(ExecutionMode.Autonomous, reloaded.ExecutionMode);
        Assert.Equal(12345, reloaded.MonthlyTokenBudget);
    }

    [Fact]
    public void ProviderCrud()
    {
        var config = new ProviderConfig
        {
            Id = "p1",
            TemplateId = "openai",
            DisplayName = "OpenAI",
            Kind = ProviderKind.OpenAiCompatible,
            BaseUrl = "https://api.openai.com/v1",
            ApiKeySlot = "key-p1",
            DefaultModel = "gpt-4o-mini",
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
        Assert.True(_storage.Save(config).Ok);
        Assert.Single(_storage.List());
        Assert.NotNull(_storage.GetProvider("p1"));

        config.DefaultModel = "gpt-4.1";
        _storage.Save(config);
        Assert.Equal("gpt-4.1", _storage.GetProvider("p1")!.DefaultModel);

        Assert.True(_storage.Remove("p1").Ok);
        Assert.Empty(_storage.List());
    }

    [Fact]
    public void ConversationAndMessagesRoundTrip()
    {
        var conversation = _storage.CreateConversation("Find the timetable");
        _storage.AddMessage(new MessageRecord { Id = Guid.NewGuid().ToString("N"), ConversationId = conversation.Id, Role = ChatRole.User, Content = "open downloads", CreatedUtc = DateTime.UtcNow });
        _storage.AddMessage(new MessageRecord { Id = Guid.NewGuid().ToString("N"), ConversationId = conversation.Id, Role = ChatRole.Assistant, Content = "done", CreatedUtc = DateTime.UtcNow });

        var messages = _storage.GetMessages(conversation.Id);
        Assert.Equal(2, messages.Count);
        Assert.Equal("open downloads", messages[0].Content);
        Assert.Equal(ChatRole.Assistant, messages[1].Role);

        Assert.True(_storage.DeleteConversation(conversation.Id).Ok);
        Assert.Empty(_storage.GetMessages(conversation.Id));
    }

    [Fact]
    public void TaskAndStepsRoundTrip()
    {
        var task = _storage.Create(new TaskRecord { Id = "t1", Title = "Summarize file", Goal = "summarize it", Status = TaskStatus.Running, CreatedUtc = DateTime.UtcNow });
        _storage.AddStep(new StepRecord { Id = "s1", TaskId = "t1", Seq = 1, Kind = "tool", Title = "files.read", Status = StepStatus.Completed, StartedUtc = DateTime.UtcNow, FinishedUtc = DateTime.UtcNow, ResultSummary = "read 2000 chars" });
        task.Status = TaskStatus.Completed;
        _storage.Update(task);

        var stored = _storage.GetTask("t1");
        Assert.NotNull(stored);
        Assert.Equal(TaskStatus.Completed, stored!.Status);

        var steps = _storage.GetSteps("t1");
        Assert.Single(steps);
        Assert.Equal("files.read", steps[0].Title);

        Assert.Single(_storage.ListRecent());
        Assert.True(_storage.DeleteAllTasks().Ok);
        Assert.Empty(_storage.ListRecent());
    }

    [Fact]
    public void UsageTotals()
    {
        _storage.Add(new UsageRecord { TsUtc = DateTime.UtcNow, ProviderId = "p1", Model = "m", PromptTokens = 100, CompletionTokens = 50, Kind = "task" });
        _storage.Add(new UsageRecord { TsUtc = DateTime.UtcNow.AddMonths(-2), ProviderId = "p1", Model = "m", PromptTokens = 999, CompletionTokens = 999, Kind = "task" });

        var (prompt, completion) = _storage.TotalsThisMonth();
        Assert.Equal(100, prompt);
        Assert.Equal(50, completion);
        Assert.Equal(2, _storage.RecentUsage().Count);
    }

    [Fact]
    public void ActivityLogRedactsSecrets()
    {
        _storage.Append(LogLevel.Warn, "test", "key sk-abcdefgh123456 was seen");
        var entries = _storage.RecentActivity(10);
        Assert.Single(entries);
        Assert.DoesNotContain("abcdefgh123456", entries[0].Message);
    }
}
