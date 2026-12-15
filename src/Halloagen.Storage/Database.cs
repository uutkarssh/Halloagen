using Microsoft.Data.Sqlite;
using Halloagen.Core;

namespace Halloagen.Storage;

/// <summary>
/// Single-connection SQLite database with a serialized access gate. Local, fast, and enough for a
/// single-user desktop app. Schema is created idempotently; a schema_info row tracks the version for
/// future migrations.
/// </summary>
public sealed class Database : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly object _gate = new();

    public string DatabasePath { get; }

    public Database(string path)
    {
        DatabasePath = path;
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        _conn = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
        }.ToString());
        _conn.Open();

        using var tx = _conn.BeginTransaction();
        ExecuteScalar("PRAGMA journal_mode=WAL;", tx);
        ExecuteScalar("PRAGMA foreign_keys=ON;", tx);
        foreach (var ddl in Schema.Sql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            ExecuteScalar(ddl + ";", tx);
        InitSchemaInfo(tx);
        tx.Commit();
    }

    private void InitSchemaInfo(SqliteTransaction tx)
    {
        var version = ExecuteScalar("SELECT MAX(version) FROM schema_info;", tx);
        if (version is null or DBNull || Convert.ToInt32(version) < 1)
            ExecuteScalar("INSERT INTO schema_info(version, applied_utc) VALUES (1, datetime('now'));", tx);
    }

    /// <summary>Runs a non-query inside the serialization gate. Parameter style: @name.</summary>
    public int Execute(string sql, Action<SqliteCommand>? bind = null)
    {
        lock (_gate)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = sql;
            bind?.Invoke(cmd);
            return cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Runs a query that returns at most one scalar.</summary>
    public object? Scalar(string sql, Action<SqliteCommand>? bind = null)
    {
        lock (_gate)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = sql;
            bind?.Invoke(cmd);
            return cmd.ExecuteScalar();
        }
    }

    /// <summary>Enumerates a query outside the write gate (readers rely on WAL).</summary>
    public List<Dictionary<string, object?>> Query(string sql, Action<SqliteCommand>? bind = null)
    {
        lock (_gate)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = sql;
            bind?.Invoke(cmd);
            using var reader = cmd.ExecuteReader();
            var rows = new List<Dictionary<string, object?>>();
            while (reader.Read())
            {
                var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < reader.FieldCount; i++)
                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                rows.Add(row);
            }
            return rows;
        }
    }

    private object? ExecuteScalar(string sql, SqliteTransaction tx)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = tx;
        return cmd.ExecuteScalar();
    }

    public static void Bind(SqliteCommand cmd, string name, object? value)
    {
        cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            try { _conn.Dispose(); } catch { /* ignore */ }
        }
    }
}

internal static class Schema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS schema_info (
            version INTEGER NOT NULL,
            applied_utc TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS settings (
            key TEXT PRIMARY KEY,
            value TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS providers (
            id TEXT PRIMARY KEY,
            template_id TEXT NOT NULL,
            display_name TEXT NOT NULL,
            kind TEXT NOT NULL,
            base_url TEXT NOT NULL,
            api_key_slot TEXT NOT NULL,
            default_model TEXT NOT NULL DEFAULT '',
            created_utc TEXT NOT NULL,
            updated_utc TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS conversations (
            id TEXT PRIMARY KEY,
            title TEXT NOT NULL,
            created_utc TEXT NOT NULL,
            updated_utc TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS messages (
            id TEXT PRIMARY KEY,
            conversation_id TEXT NOT NULL,
            role TEXT NOT NULL,
            content TEXT NOT NULL,
            created_utc TEXT NOT NULL,
            meta_json TEXT
        );
        CREATE INDEX IF NOT EXISTS ix_messages_conversation ON messages(conversation_id, created_utc);
        CREATE TABLE IF NOT EXISTS tasks (
            id TEXT PRIMARY KEY,
            title TEXT NOT NULL,
            goal TEXT NOT NULL,
            status TEXT NOT NULL,
            created_utc TEXT NOT NULL,
            updated_utc TEXT NOT NULL,
            result_summary TEXT
        );
        CREATE TABLE IF NOT EXISTS task_steps (
            id TEXT PRIMARY KEY,
            task_id TEXT NOT NULL,
            seq INTEGER NOT NULL,
            kind TEXT NOT NULL,
            title TEXT NOT NULL,
            detail_json TEXT,
            status TEXT NOT NULL,
            started_utc TEXT,
            finished_utc TEXT,
            result_summary TEXT
        );
        CREATE INDEX IF NOT EXISTS ix_steps_task ON task_steps(task_id, seq);
        CREATE TABLE IF NOT EXISTS usage_events (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            ts_utc TEXT NOT NULL,
            provider_id TEXT NOT NULL,
            model TEXT NOT NULL,
            prompt_tokens INTEGER NOT NULL DEFAULT 0,
            completion_tokens INTEGER NOT NULL DEFAULT 0,
            kind TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS activity_log (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            ts_utc TEXT NOT NULL,
            level TEXT NOT NULL,
            category TEXT NOT NULL,
            message TEXT NOT NULL
        );
        """;
}
