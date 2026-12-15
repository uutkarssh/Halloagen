using System.Windows;
using System.Windows.Controls;
using Halloagen.Agent;
using Halloagen.Core;
using Halloagen.Windows;

namespace Halloagen.App;

public partial class MainWindow : Window
{
    private readonly AppServices _services;
    private readonly HomePage _homePage;
    private readonly TasksPage _tasksPage;
    private readonly ModelsPage _modelsPage;
    private readonly PermissionsPage _permissionsPage;
    private readonly SettingsPage _settingsPage;
    private FloatingAssistantWindow? _floating;
    private GlobalHotkeyService? _hotkeys;

    private const int HotkeyStopId = 1;
    private const int HotkeyFloatingId = 2;

    public MainWindow()
    {
        InitializeComponent();
        _services = App.Services;

        _homePage = new HomePage();
        _tasksPage = new TasksPage();
        _modelsPage = new ModelsPage();
        _permissionsPage = new PermissionsPage();
        _settingsPage = new SettingsPage();

        NavList.SelectedItem = NavHome;
        PageHost.Content = _homePage;

        VersionLabel.Text = $"v{typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "0.1.0"}";

        _services.Chat.Started += () => Dispatcher.Invoke(OnAutomationStarted);
        _services.Chat.Finished += (ok, _) => Dispatcher.Invoke(OnAutomationFinished);
        _services.Activity += line => Dispatcher.Invoke(() => ActivityText.Text = line);
        _services.Chat.ApprovalNeeded += async (request, ct) =>
        {
            ApprovalDecision decision = ApprovalDecision.Denied;
            await Dispatcher.InvokeAsync(async () =>
            {
                var dialog = new ApprovalDialog();
                decision = await dialog.ShowDecisionAsync(request, this);
            });
            return decision;
        };

        RefreshHeader();
        RefreshUsage();
        RegisterHotkeys();
    }

    private void RegisterHotkeys()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            _hotkeys = new GlobalHotkeyService()
                .Add(HotkeyStopId, HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 0x58 /* X */)
                .Add(HotkeyFloatingId, HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x48 /* H */);
            _hotkeys.HotkeyPressed += id =>
            {
                Dispatcher.BeginInvoke(() =>
                {
                    if (id == HotkeyStopId) StopCurrentTask();
                    if (id == HotkeyFloatingId) ToggleFloating();
                });
            };
            _hotkeys.Start();
        }
        catch (Exception ex)
        {
            _services.Log.Log(LogLevel.Warn, "hotkeys", "Hotkey registration failed", ex);
        }
    }

    private void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PageHost is null) return;
        var selected = NavList.SelectedItem as ListBoxItem;
        PageHost.Content = selected switch
        {
            _ when selected == NavHome => _homePage,
            _ when selected == NavTasks => _tasksPage,
            _ when selected == NavModels => _modelsPage,
            _ when selected == NavPermissions => _permissionsPage,
            _ when selected == NavSettings => _settingsPage,
            _ => _homePage
        };

        if (selected == NavTasks) _tasksPage.ViewModel.LoadHistory();
        if (selected == NavPermissions) _permissionsPage.Refresh();
        if (selected == NavModels) _modelsPage.ViewModel.Load();
    }

    private void StopButton_Click(object sender, RoutedEventArgs e) => StopCurrentTask();

    private void StopCurrentTask()
    {
        _services.Chat.Cancel();
        App.Services.Voice.StopSpeaking();
    }

    public void RefreshHeader()
    {
        var roles = _services.Settings.Roles;
        ModelChip.Text = roles.Planner.IsConfigured ? $"Planner: {roles.Planner.ModelId}" : "No planner model set";
        ModeChip.Text = $"{_services.Settings.ExecutionMode} mode";
    }

    public void RefreshUsage()
    {
        var (prompt, completion) = _services.Storage.TotalsThisMonth();
        var budget = _services.Settings.MonthlyTokenBudget;
        UsageText.Text = prompt + completion == 0
            ? ""
            : $"Tokens this month: {prompt + completion:N0}{(budget > 0 ? $" / {budget:N0}" : "")}";
        if (budget > 0 && prompt + completion > budget)
            UsageText.Text += "  (budget exceeded)";
    }

    private void OnAutomationStarted()
    {
        AutomationDot.Visibility = Visibility.Visible;
        AutomationLabel.Visibility = Visibility.Visible;
    }

    private void OnAutomationFinished()
    {
        AutomationDot.Visibility = Visibility.Collapsed;
        AutomationLabel.Visibility = Visibility.Collapsed;
        RefreshUsage();
    }

    public void ToggleFloating()
    {
        if (_floating is null || !_floating.IsLoaded)
        {
            if (!_services.Settings.EnableFloatingAssistant)
            {
                _floating = new FloatingAssistantWindow();
                _floating.Show();
                return;
            }
            _floating = new FloatingAssistantWindow();
            _floating.Show();
        }
        else if (_floating.IsVisible)
        {
            _floating.Hide();
        }
        else
        {
            _floating.Show();
        }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        _hotkeys?.Dispose();
        _floating?.Close();
        base.OnClosing(e);
    }
}
