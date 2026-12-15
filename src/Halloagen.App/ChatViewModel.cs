using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Halloagen.Core;
using System.Linq;

namespace Halloagen.App;

public partial class BubbleViewModel : ObservableObject
{
    public ChatRole Role { get; init; }
    public DateTime Time { get; init; } = DateTime.Now;

    [ObservableProperty]
    private string _text = "";

    [ObservableProperty]
    private bool _isStreaming;
}

public partial class ChatViewModel : ObservableObject
{
    private readonly ChatController _chat;
    private readonly AppServices _services;

    public ObservableCollection<BubbleViewModel> Bubbles { get; } = new();

    [ObservableProperty]
    private string _input = "";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _modelLabel = "No planner model set";

    [ObservableProperty]
    private string _modeLabel = "Assisted";

    [ObservableProperty]
    private bool _voiceAvailable;

    public IReadOnlyList<(string Label, string Prompt)> QuickActions { get; } = new[]
    {
        ("Describe my screen", "Look at my screen and tell me what's open and what the focused window is."),
        ("List open windows", "List the windows that are currently open."),
        ("Open Downloads", "Open my Downloads folder."),
        ("Find a file", "Search my Downloads folder for recent files and summarize what's there."),
    };

    public ChatViewModel(ChatController chat, AppServices services)
    {
        _chat = chat;
        _services = services;
        _voiceAvailable = services.Settings.EnableVoiceInput && services.Voice.IsAvailable;

        _chat.AssistantDelta += OnAssistantDelta;
        _chat.FinalText += OnFinalText;
        _chat.TaskUpdated += OnTaskUpdated;
        _chat.StepUpdated += OnStepUpdated;
        _chat.Started += OnStarted;
        _chat.Finished += OnFinished;

        RefreshLabels();
    }

    public void RefreshLabels()
    {
        var roles = _services.Settings.Roles;
        ModelLabel = roles.Planner.IsConfigured
            ? $"{roles.Planner.ModelId}"
            : "No planner model set";
        ModeLabel = _services.Settings.ExecutionMode.ToString();
        VoiceAvailable = _services.Settings.EnableVoiceInput && _services.Voice.IsAvailable;
    }

    [RelayCommand]
    private async Task Send()
    {
        var message = Input.Trim();
        if (message.Length == 0 || IsBusy) return;

        Input = string.Empty;
        Bubbles.Add(new BubbleViewModel { Role = ChatRole.User, Text = message });
        IsBusy = true;

        try
        {
            await _chat.SendAsync(message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void CancelTask() => _chat.Cancel();

    [RelayCommand]
    private void NewConversation()
    {
        _chat.NewConversation();
        Bubbles.Clear();
    }

    [RelayCommand]
    private async Task Listen()
    {
        var heard = await _services.Voice.ListenOnceAsync(CancellationToken.None);
        if (string.IsNullOrWhiteSpace(heard)) return;
        Input = heard;
        OnPropertyChanged(nameof(Input));
    }

    private void OnStarted()
    {
        Run(() => Bubbles.Add(new BubbleViewModel { Role = ChatRole.Assistant, Text = "", IsStreaming = true }));
    }

    private void OnFinished(bool ok, string message)
    {
        Run(() =>
        {
            MarkStreamingDone();
            if (!ok) Bubbles.Add(new BubbleViewModel { Role = ChatRole.System, Text = message });
            RefreshLabels();
        });
    }

    private void OnAssistantDelta(string delta)
    {
        Run(() =>
        {
            var last = Bubbles.LastOrDefault(b => b.Role == ChatRole.Assistant && b.IsStreaming);
            if (last is null)
                Bubbles.Add(new BubbleViewModel { Role = ChatRole.Assistant, Text = delta, IsStreaming = true });
            else
                last.Text += delta;
        });
    }

    private void OnFinalText(string text)
    {
        Run(() =>
        {
            MarkStreamingDone();
            var last = Bubbles.LastOrDefault(b => b.Role == ChatRole.Assistant);
            if (last is not null && string.IsNullOrWhiteSpace(last.Text))
                last.Text = text;
        });
    }

    private void OnTaskUpdated(TaskRecord task)
    {
        Run(() => Bubbles.Add(new BubbleViewModel
        {
            Role = ChatRole.System,
            Text = $"Task {task.Status.ToString().ToLowerInvariant()}: {task.Title}",
        }));
    }

    private void OnStepUpdated(StepRecord step)
    {
        Run(() => Bubbles.Add(new BubbleViewModel
        {
            Role = ChatRole.Tool,
            Text = step.Status == StepStatus.Running
                ? $"Running {step.Title}\u2026"
                : $"{(step.Ok() ? "Done" : "Failed")}: {step.Title} \u2014 {step.ResultSummary}",
        }));
    }

    private void MarkStreamingDone()
    {
        foreach (var bubble in Bubbles.Where(b => b.IsStreaming))
            bubble.IsStreaming = false;
    }

    private static void Run(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
            dispatcher.Invoke(action);
        else
            action();
    }
}

internal static class StepExtensions
{
    public static bool Ok(this StepRecord step) => step.Status is StepStatus.Completed;
}
