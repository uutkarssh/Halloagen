using Microsoft.Data.Sqlite;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.Storage;

/// <summary>SQLite implementation of every persistence contract from Halloagen.Core.</summary>
public sealed class StorageService : ISettingsStore, IProviderStore, IConversationStore, ITaskStore, IUsageStore, IActivityLog
{
    private readonly Database _db;

    public StorageService(Database db) => _db = db;

    private static string Iso(DateTime utc) => utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
    private static DateTime ParseIso(object? v) => v is string s && DateTime.TryParse(s, null, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var dt) ? dt : DateTime.UtcNow;

    // ---------- settings ----------

    private const string SettingsKey = "app-settings";

    public AppSettings Load()
    {
        var row = _db.Query("SELECT value FROM settings WHERE key=@k", c => Database.Bind(c, "@k", SettingsKey));
        if (row.Count == 0 || row[0]["value"] is not string json) return new AppSettings();
        return Jsonx.Deserialize<AppSettings>(json) ?? new AppSettings();
    }

    public Result Save(AppSettings settings)
    {
        _db.Execute("INSERT INTO settings(key, value) VALUES (@k, @v) ON CONFLICT(key) DO UPDATE SET value=@v",
            c => { Database.Bind(c, "@k", SettingsKey); Database.Bind(c, "@v", Jsonx.Serialize(settings)); });
        return Result.Success();
    }

    // ---------- providers ----------

    public IReadOnlyList<ProviderConfig> List()
    {
        var rows = _db.Query("SELECT * FROM providers ORDER BY created_utc");
        return rows.Select(r => new ProviderConfig
        {
            Id = (string)r["id"]!,
            TemplateId = (string)r["template_id"]!,
            DisplayName = (string)r["display_name"]!,
            Kind = Enum.Parse<ProviderKind>((string)r["kind"]!),
            BaseUrl = (string)r["base_url"]!,
            ApiKeySlot = (string)r["api_key_slot"]!,
            DefaultModel = (string)r["default_model"]!,
            CreatedUtc = ParseIso(r["created_utc"]),
            UpdatedUtc = ParseIso(r["updated_utc"]),
        }).ToList();
    }

    public ProviderConfig? GetProvider(string providerId)
    {
        var rows = _db.Query("SELECT * FROM providers WHERE id=@id", c => Database.Bind(c, "@id", providerId));
        return rows.Count == 0 ? null : MapProvider(rows[0]);
    }

    private static ProviderConfig MapProvider(Dictionary<string, object?> r) => new()
    {
        Id = (string)r["id"]!,
        TemplateId = (string)r["template_id"]!,
        DisplayName = (string)r["display_name"]!,
        Kind = Enum.Parse<ProviderKind>((string)r["kind"]!),
        BaseUrl = (string)r["base_url"]!,
        ApiKeySlot = (string)r["api_key_slot"]!,
        DefaultModel = (string)r["default_model"]!,
        CreatedUtc = ParseIso(r["created_utc"]),
        UpdatedUtc = ParseIso(r["updated_utc"]),
    };

    public Result Save(ProviderConfig config)
    {
        Guard.NotNullOrWhiteSpace(config.Id, nameof(config.Id));
        Guard.NotNullOrWhiteSpace(config.DisplayName, nameof(config.DisplayName));
        Guard.NotNullOrWhiteSpace(config.BaseUrl, nameof(config.BaseUrl));
        Guard.NotNullOrWhiteSpace(config.ApiKeySlot, nameof(config.ApiKeySlot));
        config.UpdatedUtc = DateTime.UtcNow;

        _db.Execute("""
            INSERT INTO providers(id, template_id, display_name, kind, base_url, api_key_slot, default_model, created_utc, updated_utc)
            VALUES (@id, @tid, @name, @kind, @url, @slot, @model, @created, @updated)
            ON CONFLICT(id) DO UPDATE SET template_id=@tid, display_name=@name, kind=@kind, base_url=@url, api_key_slot=@slot, default_model=@model, updated_utc=@updated
            """,
            c =>
            {
                Database.Bind(c, "@id", config.Id);
                Database.Bind(c, "@tid", config.TemplateId);
                Database.Bind(c, "@name", config.DisplayName);
                Database.Bind(c, "@kind", config.Kind.ToString());
                Database.Bind(c, "@url", config.BaseUrl);
                Database.Bind(c, "@slot", config.ApiKeySlot);
                Database.Bind(c, "@model", config.DefaultModel);
                Database.Bind(c, "@created", Iso(config.CreatedUtc));
                Database.Bind(c, "@updated", Iso(config.UpdatedUtc));
            });
        return Result.Success();
    }

    public Result Remove(string providerId)
    {
        _db.Execute("DELETE FROM providers WHERE id=@id", c => Database.Bind(c, "@id", providerId));
        return Result.Success();
    }

    // ---------- conversations ----------

    public ConversationRecord CreateConversation(string title)
    {
        var record = new ConversationRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = string.IsNullOrWhiteSpace(title) ? "New conversation" : title.Trim(),
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
        _db.Execute("INSERT INTO conversations(id, title, created_utc, updated_utc) VALUES (@id, @t, @c, @u)",
            c => { Database.Bind(c, "@id", record.Id); Database.Bind(c, "@t", record.Title); Database.Bind(c, "@c", Iso(record.CreatedUtc)); Database.Bind(c, "@u", Iso(record.UpdatedUtc)); });
        return record;
    }

    public ConversationRecord? Get(string conversationId)
    {
        var rows = _db.Query("SELECT * FROM conversations WHERE id=@id", c => Database.Bind(c, "@id", conversationId));
        return rows.Count == 0 ? null : new ConversationRecord
        {
            Id = (string)rows[0]["id"]!,
            Title = (string)rows[0]["title"]!,
            CreatedUtc = ParseIso(rows[0]["created_utc"]),
            UpdatedUtc = ParseIso(rows[0]["updated_utc"]),
        };
    }

    public IReadOnlyList<ConversationRecord> ListConversations(int limit = 100)
    {
        var rows = _db.Query("SELECT * FROM conversations ORDER BY updated_utc DESC LIMIT @n", c => Database.Bind(c, "@n", limit));
        return rows.Select(r => new ConversationRecord
        {
            Id = (string)r["id"]!,
            Title = (string)r["title"]!,
            CreatedUtc = ParseIso(r["created_utc"]),
            UpdatedUtc = ParseIso(r["updated_utc"]),
        }).ToList();
    }

    public void UpdateTimestamp(string conversationId)
    {
        _db.Execute("UPDATE conversations SET updated_utc=@u WHERE id=@id",
            c => { Database.Bind(c, "@u", Iso(DateTime.UtcNow)); Database.Bind(c, "@id", conversationId); });
    }

    public void AddMessage(MessageRecord message)
    {
        _db.Execute("INSERT INTO messages(id, conversation_id, role, content, created_utc, meta_json) VALUES (@id, @c, @r, @ct, @u, @m)",
            c =>
            {
                Database.Bind(c, "@id", message.Id);
                Database.Bind(c, "@c", message.ConversationId);
                Database.Bind(c, "@r", message.Role.ToString());
                Database.Bind(c, "@ct", message.Content);
                Database.Bind(c, "@u", Iso(message.CreatedUtc));
                Database.Bind(c, "@m", message.MetaJson);
            });
        UpdateTimestamp(message.ConversationId);
    }

    public IReadOnlyList<MessageRecord> GetMessages(string conversationId)
    {
        var rows = _db.Query("SELECT * FROM messages WHERE conversation_id=@c ORDER BY created_utc", c => Database.Bind(c, "@c", conversationId));
        return rows.Select(r => new MessageRecord
        {
            Id = (string)r["id"]!,
            ConversationId = (string)r["conversation_id"]!,
            Role = Enum.Parse<ChatRole>((string)r["role"]!),
            Content = (string)r["content"]!,
            CreatedUtc = ParseIso(r["created_utc"]),
            MetaJson = r["meta_json"] as string,
        }).ToList();
    }

    public Result DeleteConversation(string conversationId)
    {
        _db.Execute("DELETE FROM messages WHERE conversation_id=@c", c => Database.Bind(c, "@c", conversationId));
        _db.Execute("DELETE FROM conversations WHERE id=@id", c => Database.Bind(c, "@id", conversationId));
        return Result.Success();
    }

    public Result DeleteAllConversations()
    {
        _db.Execute("DELETE FROM messages");
        _db.Execute("DELETE FROM conversations");
        return Result.Success();
    }

    // ---------- tasks ----------

    public TaskRecord Create(TaskRecord record)
    {
        record.UpdatedUtc = DateTime.UtcNow;
        _db.Execute("INSERT INTO tasks(id, title, goal, status, created_utc, updated_utc, result_summary) VALUES (@id, @t, @g, @s, @c, @u, @r)",
            c =>
            {
                Database.Bind(c, "@id", record.Id);
                Database.Bind(c, "@t", record.Title);
                Database.Bind(c, "@g", record.Goal);
                Database.Bind(c, "@s", record.Status.ToString());
                Database.Bind(c, "@c", Iso(record.CreatedUtc));
                Database.Bind(c, "@u", Iso(record.UpdatedUtc));
                Database.Bind(c, "@r", record.ResultSummary);
            });
        return record;
    }

    public void Update(TaskRecord record)
    {
        record.UpdatedUtc = DateTime.UtcNow;
        _db.Execute("UPDATE tasks SET title=@t, status=@s, updated_utc=@u, result_summary=@r WHERE id=@id",
            c =>
            {
                Database.Bind(c, "@t", record.Title);
                Database.Bind(c, "@s", record.Status.ToString());
                Database.Bind(c, "@u", Iso(record.UpdatedUtc));
                Database.Bind(c, "@r", record.ResultSummary);
                Database.Bind(c, "@id", record.Id);
            });
    }

    public void AddStep(StepRecord step)
    {
        _db.Execute("""
            INSERT INTO task_steps(id, task_id, seq, kind, title, detail_json, status, started_utc, finished_utc, result_summary)
            VALUES (@id, @tid, @seq, @kind, @title, @detail, @status, @started, @finished, @result)
            ON CONFLICT(id) DO UPDATE SET status=@status, finished_utc=@finished, result_summary=@result
            """,
            c =>
            {
                Database.Bind(c, "@id", step.Id);
                Database.Bind(c, "@tid", step.TaskId);
                Database.Bind(c, "@seq", step.Seq);
                Database.Bind(c, "@kind", step.Kind);
                Database.Bind(c, "@title", step.Title);
                Database.Bind(c, "@detail", step.DetailJson);
                Database.Bind(c, "@status", step.Status.ToString());
                Database.Bind(c, "@started", step.StartedUtc is { } s ? Iso(s) : null);
                Database.Bind(c, "@finished", step.FinishedUtc is { } f ? Iso(f) : null);
                Database.Bind(c, "@result", step.ResultSummary);
            });
    }

    public void UpdateStep(StepRecord step) => AddStep(step);

    public TaskRecord? GetTask(string taskId)
    {
        var rows = _db.Query("SELECT * FROM tasks WHERE id=@id", c => Database.Bind(c, "@id", taskId));
        return MapTasks(rows).FirstOrDefault();
    }

    public IReadOnlyList<StepRecord> GetSteps(string taskId)
    {
        var rows = _db.Query("SELECT * FROM task_steps WHERE task_id=@id ORDER BY seq", c => Database.Bind(c, "@id", taskId));
        return rows.Select(r => new StepRecord
        {
            Id = (string)r["id"]!,
            TaskId = (string)r["task_id"]!,
            Seq = Convert.ToInt32(r["seq"]),
            Kind = (string)r["kind"]!,
            Title = (string)r["title"]!,
            DetailJson = r["detail_json"] as string,
            Status = Enum.Parse<StepStatus>((string)r["status"]!),
            StartedUtc = r["started_utc"] is string st ? ParseIso(st) : null,
            FinishedUtc = r["finished_utc"] is string fi ? ParseIso(fi) : null,
            ResultSummary = r["result_summary"] as string,
        }).ToList();
    }

    public IReadOnlyList<TaskRecord> ListRecent(int limit = 50)
    {
        var rows = _db.Query("SELECT * FROM tasks ORDER BY updated_utc DESC LIMIT @n", c => Database.Bind(c, "@n", limit));
        return MapTasks(rows);
    }

    private static List<TaskRecord> MapTasks(List<Dictionary<string, object?>> rows) =>
        rows.Select(r => new TaskRecord
        {
            Id = (string)r["id"]!,
            Title = (string)r["title"]!,
            Goal = (string)r["goal"]!,
            Status = Enum.Parse<Halloagen.Core.TaskStatus>((string)r["status"]!),
            CreatedUtc = ParseIso(r["created_utc"]),
            UpdatedUtc = ParseIso(r["updated_utc"]),
            ResultSummary = r["result_summary"] as string,
        }).ToList();

    public Result DeleteAllTasks()
    {
        _db.Execute("DELETE FROM task_steps");
        _db.Execute("DELETE FROM tasks");
        return Result.Success();
    }

    // ---------- usage ----------

    public void Add(UsageRecord record)
    {
        _db.Execute("INSERT INTO usage_events(ts_utc, provider_id, model, prompt_tokens, completion_tokens, kind) VALUES (@ts, @p, @m, @pt, @ct, @k)",
            c =>
            {
                Database.Bind(c, "@ts", Iso(record.TsUtc));
                Database.Bind(c, "@p", record.ProviderId);
                Database.Bind(c, "@m", record.Model);
                Database.Bind(c, "@pt", record.PromptTokens);
                Database.Bind(c, "@ct", record.CompletionTokens);
                Database.Bind(c, "@k", record.Kind);
            });
    }

    public (long prompt, long completion) TotalsThisMonth()
    {
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var row = _db.Query(
            "SELECT COALESCE(SUM(prompt_tokens),0) AS p, COALESCE(SUM(completion_tokens),0) AS c FROM usage_events WHERE ts_utc >= @from",
            c => Database.Bind(c, "@from", Iso(monthStart)));
        if (row.Count == 0) return (0, 0);
        return (Convert.ToInt64(row[0]["p"]), Convert.ToInt64(row[0]["c"]));
    }

    public IReadOnlyList<UsageRecord> RecentUsage(int limit = 100)
    {
        var rows = _db.Query("SELECT * FROM usage_events ORDER BY id DESC LIMIT @n", c => Database.Bind(c, "@n", limit));
        return rows.Select(r => new UsageRecord
        {
            Id = Convert.ToInt64(r["id"]!),
            TsUtc = ParseIso(r["ts_utc"]),
            ProviderId = (string)r["provider_id"]!,
            Model = (string)r["model"]!,
            PromptTokens = Convert.ToInt64(r["prompt_tokens"] ?? 0L),
            CompletionTokens = Convert.ToInt64(r["completion_tokens"] ?? 0L),
            Kind = (string)r["kind"]!,
        }).ToList();
    }

    // ---------- activity ----------

    public void Append(LogLevel level, string category, string message)
    {
        var safe = SecretRedactor.Redact(message);
        _db.Execute("INSERT INTO activity_log(ts_utc, level, category, message) VALUES (@ts, @l, @cat, @m)",
            c =>
            {
                Database.Bind(c, "@ts", Iso(DateTime.UtcNow));
                Database.Bind(c, "@l", level.ToString());
                Database.Bind(c, "@cat", category);
                Database.Bind(c, "@m", safe);
            });
    }

    public IReadOnlyList<ActivityRecord> RecentActivity(int limit = 100)
    {
        var rows = _db.Query("SELECT * FROM activity_log ORDER BY id DESC LIMIT @n", c => Database.Bind(c, "@n", limit));
        return rows.Select(r => new ActivityRecord
        {
            Id = Convert.ToInt64(r["id"]!),
            TsUtc = ParseIso(r["ts_utc"]),
            Level = Enum.TryParse<LogLevel>((string)r["level"]!, out var lv) ? lv : LogLevel.Info,
            Category = (string)r["category"]!,
            Message = (string)r["message"]!,
        }).ToList();
    }

    public Result Clear()
    {
        _db.Execute("DELETE FROM activity_log");
        return Result.Success();
    }
}
