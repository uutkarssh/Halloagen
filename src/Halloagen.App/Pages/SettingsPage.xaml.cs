using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Halloagen.Core;

namespace Halloagen.App;

public partial class SettingsPage : UserControl
{
    private bool _loading;

    public SettingsPage()
    {
        InitializeComponent();
        _loading = true;

        var settings = App.Services.Settings;
        ThemeDark.IsChecked = settings.Theme == ThemePreference.Dark;
        ThemeLight.IsChecked = settings.Theme == ThemePreference.Light;
        StartupCheck.IsChecked = settings.LaunchAtLogin;
        VoiceInputCheck.IsChecked = settings.EnableVoiceInput;
        SpeakCheck.IsChecked = settings.SpeakResponses;
        FormatJpeg.IsChecked = settings.ScreenshotFormat == ScreenshotFormat.Jpeg;
        FormatPng.IsChecked = settings.ScreenshotFormat == ScreenshotFormat.Png;
        MaxWidthBox.Text = settings.ScreenshotMaxWidth.ToString();
        DiagnosticsCheck.IsChecked = settings.DiagnosticLogging;
        DataFolderText.Text = AppData.DataFolder();
        AboutVersion.Text = $"Halloagen v{typeof(SettingsPage).Assembly.GetName().Version?.ToString(3) ?? "0.1.0"} (MIT license)";

        _loading = false;
    }

    private void ThemeDark_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.ApplyTheme(ThemePreference.Dark);
        App.Services.Settings.Theme = ThemePreference.Dark;
        App.Services.SaveSettings();
    }

    private void ThemeLight_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.ApplyTheme(ThemePreference.Light);
        App.Services.Settings.Theme = ThemePreference.Light;
        App.Services.SaveSettings();
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.Services.Settings.LaunchAtLogin = StartupCheck.IsChecked == true;
        App.Services.SaveSettings();
        ApplyLaunchAtLogin(StartupCheck.IsChecked == true);
    }

    private static void ApplyLaunchAtLogin(bool enable)
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (enable)
                key?.SetValue("Halloagen", Environment.ProcessPath ?? "");
            else
                key?.DeleteValue("Halloagen", throwOnMissingValue: false);
        }
        catch
        {
            // Registry access denied or unavailable: the preference simply won't stick.
        }
    }

    private void VoiceInput_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.Services.Settings.EnableVoiceInput = VoiceInputCheck.IsChecked == true;
        App.Services.SaveSettings();
    }

    private void Speak_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.Services.Settings.SpeakResponses = SpeakCheck.IsChecked == true;
        App.Services.SaveSettings();
    }

    private void TestVoice_Click(object sender, RoutedEventArgs e)
    {
        _ = App.Services.Voice.SpeakAsync("Halloagen voice is working.", CancellationToken.None);
    }

    private void Format_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.Services.Settings.ScreenshotFormat = FormatJpeg.IsChecked == true ? ScreenshotFormat.Jpeg : ScreenshotFormat.Png;
        App.Services.SaveSettings();
    }

    private void MaxWidth_Changed(object sender, TextChangedEventArgs e)
    {
        if (_loading) return;
        if (int.TryParse(MaxWidthBox.Text, out var width) && width >= 320 && width <= 3840)
        {
            App.Services.Settings.ScreenshotMaxWidth = width;
            App.Services.SaveSettings();
        }
    }

    private void Diagnostics_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        App.Services.Settings.DiagnosticLogging = DiagnosticsCheck.IsChecked == true;
        App.Services.SaveSettings();
    }

    private void DeleteConversations_Click(object sender, RoutedEventArgs e)
    {
        if (Confirm("Delete all conversations?")) App.Services.Storage.DeleteAllConversations();
    }

    private void DeleteTasks_Click(object sender, RoutedEventArgs e)
    {
        if (Confirm("Delete all task history?")) App.Services.Storage.DeleteAllTasks();
    }

    private void DeleteKeys_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm("Remove the stored API keys of all providers?")) return;
        foreach (var config in App.Services.Storage.List())
            App.Services.Secrets.Delete(config.ApiKeySlot);
    }

    private static bool Confirm(string message) =>
        MessageBox.Show(message, "Data management", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private void Link_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { /* offline */ }
    }
}
