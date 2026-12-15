using System.Windows;
using System.Windows.Controls;
using Halloagen.Core;

namespace Halloagen.App;

public partial class PermissionsPage : UserControl
{
    private bool _loading;

    public PermissionsPage()
    {
        InitializeComponent();
        Refresh();
    }

    public void Refresh()
    {
        _loading = true;
        var settings = App.Services.Settings;

        var mode = settings.ExecutionMode;
        ModeObserve.IsChecked = mode == ExecutionMode.Observe;
        ModeAssisted.IsChecked = mode == ExecutionMode.Assisted;
        ModeAutonomous.IsChecked = mode == ExecutionMode.Autonomous;
        ModeHelp.Text = mode switch
        {
            ExecutionMode.Observe => "The assistant can look at the screen and answer questions, but nothing on the computer is controlled.",
            ExecutionMode.Assisted => "Permitted actions run; anything risky or sensitive stops and asks you first.",
            _ => "A sequence of low-risk actions may run without pausing; destructive or sensitive actions still ask first."
        };

        ToggleScreen.IsChecked = settings.Permissions.ScreenAccess;
        ToggleInput.IsChecked = settings.Permissions.InputControl;
        ToggleFiles.IsChecked = settings.Permissions.FileSystemAccess;
        ToggleBrowser.IsChecked = settings.Permissions.BrowserAccess;
        ToggleApps.IsChecked = settings.Permissions.ApplicationLaunch;
        ToggleVoice.IsChecked = settings.Permissions.VoiceAccess;
        ToggleSensitive.IsChecked = settings.Permissions.AlwaysConfirmSensitive;

        _loading = false;
        LoadActivity();
    }

    private void ModeObserve_Checked(object sender, RoutedEventArgs e) => SetMode(ExecutionMode.Observe);
    private void ModeAssisted_Checked(object sender, RoutedEventArgs e) => SetMode(ExecutionMode.Assisted);
    private void ModeAutonomous_Checked(object sender, RoutedEventArgs e) => SetMode(ExecutionMode.Autonomous);

    private void SetMode(ExecutionMode mode)
    {
        if (_loading) return;
        App.Services.Settings.ExecutionMode = mode;
        App.Services.SaveSettings();
        Refresh();
    }

    private void Toggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var settings = App.Services.Settings.Permissions;
        settings.ScreenAccess = ToggleScreen.IsChecked == true;
        settings.InputControl = ToggleInput.IsChecked == true;
        settings.FileSystemAccess = ToggleFiles.IsChecked == true;
        settings.BrowserAccess = ToggleBrowser.IsChecked == true;
        settings.ApplicationLaunch = ToggleApps.IsChecked == true;
        settings.VoiceAccess = ToggleVoice.IsChecked == true;
        settings.AlwaysConfirmSensitive = ToggleSensitive.IsChecked == true;
        App.Services.SaveSettings();
    }

    private void StopNow_Click(object sender, RoutedEventArgs e)
    {
        App.Services.Chat.Cancel();
        App.Services.Voice.StopSpeaking();
    }

    private void RevokeAll_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Disable every permission category and switch to Observe mode?", "Revoke permissions",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        var settings = App.Services.Settings;
        settings.ExecutionMode = ExecutionMode.Observe;
        settings.Permissions = new PermissionSettings
        {
            ScreenAccess = false,
            InputControl = false,
            FileSystemAccess = false,
            BrowserAccess = false,
            ApplicationLaunch = false,
            VoiceAccess = false,
            AlwaysConfirmSensitive = true,
        };
        App.Services.SaveSettings();
        Refresh();
    }

    private void LoadActivity()
    {
        ActivityList.ItemsSource = App.Services.Storage.RecentActivity(80);
    }

    private void ClearActivity_Click(object sender, RoutedEventArgs e)
    {
        App.Services.Storage.Clear();
        LoadActivity();
    }
}
