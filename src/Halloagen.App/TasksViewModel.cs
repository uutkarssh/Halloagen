using System.Collections.ObjectModel;
using System.Windows;
using TaskStatus = Halloagen.Core.TaskStatus;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Halloagen.Core;

namespace Halloagen.App;

public partial class StepViewModel : ObservableObject
{
    public int Seq { get; init; }
    public string Title { get; init; } = "";
    public string Kind { get; init; } = "tool";

    [ObservableProperty]
    private string _status = "Pending";

    [ObservableProperty]
    private string _result = "";

    public string StatusGlyph => Status switch
    {
        "Completed" => "\u2713",
        "Failed" => "\u2715",
        "Running" => "\u25B8",
        _ => "\u2022",
    };
}

public partial class TasksViewModel : ObservableObject
{
    private readonly ChatController _chat;
    private readonly AppServices _services;

    public ObservableCollection<StepViewModel> CurrentSteps { get; } = new();
    public ObservableCollection<TaskRecord> History { get; } = new();
    public ObservableCollection<StepRecord> SelectedHistorySteps { get; } = new();

    [ObservableProperty]
    private string _currentTitle = "\u2014";

    [ObservableProperty]
    private string _currentStatus = "Idle";

    [ObservableProperty]
    private string _resultText = "";

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private bool _isPaused;

    [ObservableProperty]
    private TaskRecord? _selectedHistory;

    public TasksViewModel(ChatController chat, AppServices services)
    {
        _chat = chat;
        _services = services;
        _chat.TaskUpdated += OnTaskUpdated;
        _chat.StepUpdated += OnStepUpdated;
        _chat.Finished += OnFinished;
    }

    public void LoadHistory()
    {
        History.Clear();
        foreach (var task in _services.Storage.ListRecent(100))
            History.Add(task);
    }

    [RelayCommand]
    private void PauseTask()
    {
        _chat.PauseTask();
        IsPaused = true;
    }

    [RelayCommand]
    private void ResumeTask()
    {
        _chat.ResumeTask();
        IsPaused = false;
    }

    [RelayCommand]
    private void CancelTask() => _chat.Cancel();

    partial void OnSelectedHistoryChanged(TaskRecord? value)
    {
        SelectedHistorySteps.Clear();
        if (value is null) return;
        foreach (var step in _services.Storage.GetSteps(value.Id))
            SelectedHistorySteps.Add(step);
    }

    private void OnTaskUpdated(TaskRecord task)
    {
        Run(() =>
        {
            CurrentTitle = task.Title;
            CurrentStatus = task.Status.ToString();
            IsRunning = task.Status is TaskStatus.Running or TaskStatus.AwaitingApproval;
            ResultText = task.ResultSummary ?? "";
            if (task.ResultSummary is not null && task.Status is TaskStatus.Completed or TaskStatus.Failed)
                LoadHistory();
        });
    }

    private void OnStepUpdated(StepRecord step)
    {
        Run(() =>
        {
            if (step.Status == StepStatus.Running)
            {
                CurrentSteps.Add(new StepViewModel { Seq = step.Seq, Title = step.Title, Kind = step.Kind, Status = "Running" });
            }
            else
            {
                var existing = CurrentSteps.LastOrDefault(s => s.Seq == step.Seq && s.Title == step.Title);
                if (existing is null)
                    CurrentSteps.Add(new StepViewModel { Seq = step.Seq, Title = step.Title, Kind = step.Kind, Status = step.Status.ToString(), Result = step.ResultSummary ?? "" });
                else
                {
                    existing.Status = step.Status.ToString();
                    existing.Result = step.ResultSummary ?? "";
                    OnPropertyChanged(nameof(CurrentSteps));
                }
            }
        });
    }

    private void OnFinished(bool ok, string message)
    {
        Run(() =>
        {
            IsRunning = false;
            IsPaused = false;
            CurrentStatus = ok ? "Completed" : "Stopped";
            if (!string.IsNullOrEmpty(message) && ok)
                ResultText = message;
            CurrentSteps.Clear();
            SelectedHistory = null;
        });
    }

    private static void Run(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
            dispatcher.Invoke(action);
        else
            action();
    }
}
