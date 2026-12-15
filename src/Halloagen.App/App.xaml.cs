using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Halloagen.Core;

namespace Halloagen.App;

public partial class App : Application
{
    private static Mutex? _singleInstanceMutex;
    public static AppServices Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "Halloagen.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("Halloagen is already running. Check the taskbar or the floating assistant.",
                "Halloagen", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandled;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandled;
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Services?.Log.Log(LogLevel.Error, "unobserved", "Task crashed", args.Exception);
            args.SetObserved();
        };

        try
        {
            Services = AppServices.Create();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Halloagen could not start: {ex.Message}\n\nDetails are in the log under {AppData.DataFolder()}.",
                "Halloagen", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private void OnDispatcherUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Services?.Log.Log(LogLevel.Error, "unhandled", "UI exception", e.Exception);
        MessageBox.Show("Something went wrong, but the app recovered. Details are in the log.",
            "Halloagen", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }

    private void OnDomainUnhandled(object? sender, UnhandledExceptionEventArgs e)
    {
        try
        {
            Services?.Log.Log(LogLevel.Error, "unhandled", "Fatal exception", e.ExceptionObject as Exception);
        }
        catch { /* logging must never throw */ }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { Services?.Dispose(); } catch { /* ignore */ }
        try { _singleInstanceMutex?.ReleaseMutex(); } catch { /* ignore */ }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Switches the theme dictionary (dark is Colors.xaml, light is Colors.Light.xaml).</summary>
    public static void ApplyTheme(ThemePreference theme)
    {
        var source = theme == ThemePreference.Light ? "Theme/Colors.Light.xaml" : "Theme/Colors.xaml";
        var dictionaries = Current.Resources.MergedDictionaries;
        dictionaries[0] = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
    }
}
