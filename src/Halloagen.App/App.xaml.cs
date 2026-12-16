using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Halloagen.Core;

namespace Halloagen.App;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "Halloagen.SingleInstance";
    private const string ActivateSignalName = "Halloagen.Activate";
    private static readonly TimeSpan StartupWatchdogTimeout = TimeSpan.FromSeconds(45);

    private static Mutex? _singleInstanceMutex;
    private static EventWaitHandle? _activateSignal;
    private static RegisteredWaitHandle? _activateRegistration;
    private static Timer? _startupWatchdog;

    public static AppServices Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out var isFirst);
        if (!isFirst)
        {
            // Another instance owns the lock. Ask it to surface its window, then leave.
            TryActivateRunningInstance();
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

        ListenForActivationRequests();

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

        // Guard: a process that never shows a window must not live on invisibly
        // while holding the single-instance lock.
        StartStartupWatchdog();

        try
        {
            CreateAndShowMainWindow();
        }
        catch (Exception ex)
        {
            Services.Log.Log(LogLevel.Error, "startup", "Main window creation failed", ex);
            MessageBox.Show($"Halloagen could not start: {ex.Message}\n\nDetails are in the log under {AppData.DataFolder()}.",
                "Halloagen", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <summary>Second instance: poke the running instance so it brings its window to the front.</summary>
    private static void TryActivateRunningInstance()
    {
        var activated = false;
        try
        {
            if (EventWaitHandle.TryOpenExisting(ActivateSignalName, out var signal))
            {
                signal.Set();
                signal.Dispose();
                activated = true;
            }
        }
        catch { /* best effort — fall back to the plain message */ }

        var message = activated
            ? "Halloagen is already running — its window has been brought to the front.\n\n" +
              "If you still see nothing: press Ctrl+Shift+Esc (Task Manager), find Halloagen under Apps or Background processes, " +
              "choose End task, then start Halloagen again."
            : "Halloagen is already running, but its window could not be activated.\n\n" +
              "Press Ctrl+Shift+Esc (Task Manager), find Halloagen under Apps or Background processes, " +
              "choose End task, then start Halloagen again.";
        MessageBox.Show(message, "Halloagen", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>First instance: watch for activation pokes from later launches.</summary>
    private void ListenForActivationRequests()
    {
        try
        {
            _activateSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateSignalName);
            _activateRegistration = ThreadPool.RegisterWaitForSingleObject(
                _activateSignal,
                (_, _) => Dispatcher.BeginInvoke(ActivateMainWindow),
                null,
                Timeout.Infinite,
                executeOnlyOnce: false);
        }
        catch { /* not fatal: the fallback is the Task Manager hint in the second-instance dialog */ }
    }

    /// <summary>Startup path: create and show the main window. Throws on failure so startup can exit cleanly.</summary>
    private void CreateAndShowMainWindow()
    {
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        StopStartupWatchdog();
    }

    /// <summary>Activation path: never throws — shows, un-minimizes or recreates the main window.</summary>
    private void ActivateMainWindow()
    {
        try
        {
            if (MainWindow is null || !MainWindow.IsLoaded)
            {
                CreateAndShowMainWindow();
                return;
            }

            if (MainWindow.WindowState == WindowState.Minimized)
                MainWindow.WindowState = WindowState.Normal;
            MainWindow.Show();
            MainWindow.Activate();
        }
        catch (Exception ex)
        {
            try { Services?.Log.Log(LogLevel.Error, "startup", "Could not activate the main window", ex); }
            catch { /* logging must never throw */ }
        }
    }

    /// <summary>If the main window has not appeared within the timeout, exit loudly instead of ghosting.</summary>
    private static void StartStartupWatchdog()
    {
        _startupWatchdog = new Timer(_ =>
        {
            var app = Current;
            if (app is null || app.MainWindow is { IsVisible: true })
            {
                StopStartupWatchdog();
                return;
            }

            try { Services?.Log.Log(LogLevel.Error, "startup", $"Main window not visible after {StartupWatchdogTimeout.TotalSeconds:0}s — exiting to avoid an invisible background instance."); }
            catch { /* logging must never throw */ }

            Environment.FailFast(
                "Halloagen startup watchdog: the main window did not appear within " +
                $"{StartupWatchdogTimeout.TotalSeconds:0}s. Exiting instead of running invisibly. " +
                $"Details are in the log under {AppData.DataFolder()}.");
        }, null, StartupWatchdogTimeout, Timeout.InfiniteTimeSpan);
    }

    private static void StopStartupWatchdog()
    {
        var timer = Interlocked.Exchange(ref _startupWatchdog, null);
        timer?.Dispose();
    }

    private void OnDispatcherUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Services?.Log.Log(LogLevel.Error, "unhandled", "UI exception", e.Exception);

        if (MainWindow is null)
        {
            // Startup never completed. Recovering here would leave a headless process
            // holding the single-instance lock; exit cleanly instead.
            MessageBox.Show(
                $"Halloagen failed to start: {e.Exception.Message}\n\nDetails are in the log under {AppData.DataFolder()}.",
                "Halloagen", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
            Shutdown(1);
            return;
        }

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
        try { _activateRegistration?.Unregister(null); } catch { /* ignore */ }
        try { _activateSignal?.Dispose(); } catch { /* ignore */ }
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
