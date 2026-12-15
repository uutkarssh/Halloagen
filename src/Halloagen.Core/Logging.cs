namespace Halloagen.Core;

public interface ILogService
{
    void Log(LogLevel level, string category, string message, Exception? ex = null);
}

/// <summary>Rolling daily file log. Never throws; every message is secret-redacted.</summary>
public sealed class FileLogService : ILogService
{
    private readonly string _dir;
    private readonly object _sync = new();

    public FileLogService(string dir)
    {
        _dir = dir;
        try { Directory.CreateDirectory(dir); } catch { /* logging must never throw */ }
    }

    public void Log(LogLevel level, string category, string message, Exception? ex = null)
    {
        try
        {
            var safeMessage = SecretRedactor.Redact(message);
            var safeEx = ex is null ? "" : "\n  exception: " + SecretRedactor.Redact(ex.ToString());
            var line = $"{DateTime.UtcNow:yyyy-MM-dd'T'HH:mm:ss.fff'Z'} [{level,-5}] [{category}] {safeMessage}{safeEx}";
            lock (_sync)
            {
                File.AppendAllText(Path.Combine(_dir, $"halloagen-{DateTime.UtcNow:yyyyMMdd}.log"), line + Environment.NewLine);
            }
        }
        catch { /* logging must never throw */ }
    }
}

/// <summary>Fans log events out to several sinks (e.g. file + database).</summary>
public sealed class CompositeLogService : ILogService
{
    private readonly IReadOnlyList<ILogService> _sinks;

    public CompositeLogService(params ILogService[] sinks) => _sinks = sinks;

    public void Log(LogLevel level, string category, string message, Exception? ex = null)
    {
        foreach (var sink in _sinks)
        {
            try { sink.Log(level, category, message, ex); } catch { /* never throw */ }
        }
    }
}

public sealed class NullLogService : ILogService
{
    public static readonly NullLogService Instance = new();
    public void Log(LogLevel level, string category, string message, Exception? ex = null) { }
}
