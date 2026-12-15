namespace Halloagen.Core;

/// <summary>
/// Modular voice feature. Microphone input is strictly opt-in and never continuously monitored.
/// Implementations must degrade gracefully when no microphone or speech API is available.
/// </summary>
public interface IVoiceService
{
    bool IsAvailable { get; }
    /// <summary>Recognizes one utterance (push-to-talk style). Returns null on no-speech/unsupported.</summary>
    Task<string?> ListenOnceAsync(CancellationToken ct);
    /// <summary>Speaks text locally (no network calls).</summary>
    Task SpeakAsync(string text, CancellationToken ct);
    void StopSpeaking();
}

public sealed class NullVoiceService : IVoiceService
{
    public static readonly NullVoiceService Instance = new();
    public bool IsAvailable => false;
    public Task<string?> ListenOnceAsync(CancellationToken ct) => Task.FromResult<string?>(null);
    public Task SpeakAsync(string text, CancellationToken ct) => Task.CompletedTask;
    public void StopSpeaking() { }
}

/// <summary>Where application data lives; surfaced in the UI so users know exactly what is stored.</summary>
public static class AppData
{
    public static string DataFolder()
    {
        if (OperatingSystem.IsWindows())
        {
            var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(baseDir)) return Path.Combine(baseDir, "Halloagen");
        }
        // Development/test fallback next to the current directory.
        return Path.Combine(AppContext.BaseDirectory, "halloagen-data");
    }

    public static string DatabasePath() => Path.Combine(DataFolder(), "halloagen.db");
    public static string LogsFolder() => Path.Combine(DataFolder(), "logs");
}
