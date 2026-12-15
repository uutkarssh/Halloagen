using System.Speech.Recognition;
using System.Speech.Synthesis;
using Halloagen.Core;

namespace Halloagen.Voice;

/// <summary>
/// Voice module built on System.Speech (Windows built-in voices; text-to-speech is fully local and
/// offline). Speech recognition is push-to-talk, one utterance at a time, on an opt-in basis —
/// the microphone is never continuously monitored. Recognition quality is desktop-grade and
/// therefore labelled Experimental in the docs.
/// </summary>
public sealed class WindowsVoiceService : IVoiceService
{
    private SpeechSynthesizer? _synth;
    private readonly object _speakLock = new();

    public bool IsAvailable => OperatingSystem.IsWindows();

    public Task<string?> ListenOnceAsync(CancellationToken ct)
    {
        if (!IsAvailable) return Task.FromResult<string?>(null);

        return Task.Run(() =>
        {
            try
            {
                using var recognizer = new SpeechRecognitionEngine();
                recognizer.LoadGrammar(new DictationGrammar());
                recognizer.InitialSilenceTimeout = TimeSpan.FromSeconds(4);
                recognizer.BabbleTimeout = TimeSpan.FromSeconds(4);
                recognizer.SetInputToDefaultAudioDevice();

                using var done = new ManualResetEventSlim(false);
                string? recognized = null;
                recognizer.SpeechRecognized += (_, e) => { recognized = e.Result?.Text; done.Set(); };
                recognizer.RecognizeCompleted += (_, _) => done.Set();

                recognizer.RecognizeAsync(RecognizeMode.Single);
                try
                {
                    using var registration = ct.Register(() => { try { recognizer.RecognizeAsyncCancel(); } catch { /* ignore */ } });
                    if (!done.Wait(12000) || ct.IsCancellationRequested)
                        return null;
                }
                finally
                {
                    try { recognizer.RecognizeAsyncCancel(); } catch { /* ignore */ }
                }
                return recognized;
            }
            catch
            {
                // No microphone, no speech runtime or recognition refused: degrade silently.
                return null;
            }
        }, CancellationToken.None);
    }

    public Task SpeakAsync(string text, CancellationToken ct)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(text)) return Task.CompletedTask;

        lock (_speakLock)
        {
            try
            {
                _synth ??= new SpeechSynthesizer();
                _synth.SpeakAsyncCancelAll();
                var clipped = text.Length > 1200 ? text[..1200] : text;
                _synth.SpeakAsync(clipped);
            }
            catch { /* voice problems never break the chat */ }
        }
        return Task.CompletedTask;
    }

    public void StopSpeaking()
    {
        lock (_speakLock)
        {
            try { _synth?.SpeakAsyncCancelAll(); } catch { /* ignore */ }
        }
    }

    public void Dispose()
    {
        lock (_speakLock)
        {
            try { _synth?.Dispose(); } catch { /* ignore */ }
            _synth = null;
        }
    }
}
