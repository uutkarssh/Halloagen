using System.Diagnostics;
using Halloagen.Agent;
using Halloagen.AI;
using Halloagen.Core;
using Halloagen.Providers;
using Halloagen.Security;
using Halloagen.Storage;
using Halloagen.Windows;

namespace Halloagen.App;

/// <summary>
/// Application composition root, built once at startup. Deliberately explicit (no DI container):
/// a desktop app this size is easier to reason about and lighter without one.
/// </summary>
public sealed class AppServices : IDisposable
{
    public Database Database { get; private set; } = null!;
    public StorageService Storage { get; private set; } = null!;
    public AppSettings Settings { get; private set; } = null!;
    public ILogService Log { get; private set; } = null!;
    public CredentialStore Secrets { get; private set; } = null!;
    public ProviderRuntime Providers { get; private set; } = null!;
    public ModelRouter Router { get; private set; } = null!;
    public PermissionService Permissions { get; private set; } = null!;
    public ToolRegistry Tools { get; private set; } = null!;
    public AgentEngine Engine { get; private set; } = null!;
    public ChatController Chat { get; private set; } = null!;
    public IVoiceService Voice { get; private set; } = null!;

    public ScreenCaptureService Capture { get; private set; } = null!;
    public WindowService Windows { get; private set; } = null!;
    public UiAutomationService Automation { get; private set; } = null!;
    public InputSimulator Input { get; private set; } = null!;
    public ProcessService Processes { get; private set; } = null!;
    public GlobalHotkeyService Hotkeys { get; private set; } = null!;

    public event Action<string>? Activity;

    public static AppServices Create() => new AppServices().Initialize();

    private AppServices() { }

    private AppServices Initialize()
    {
        var dataFolder = AppData.DataFolder();
        Database = new Database(AppData.DatabasePath());
        Storage = new StorageService(Database);
        Settings = Storage.Load();

        Log = new FileLogService(AppData.LogsFolder());

        Secrets = new CredentialStore();

        Providers = new ProviderRuntime(Storage, Secrets);

        Router = new ModelRouter(
            () => Storage.List(),
            cfg => Providers.Resolve(cfg),
            () => Settings.Roles);

        Permissions = new PermissionService(() => Settings);

        Capture = new ScreenCaptureService();
        Windows = new WindowService();
        Automation = new UiAutomationService();
        Input = new InputSimulator();
        Processes = new ProcessService();

        var vision = new VisionBridge(Router, Storage, () => Settings);
        Tools = ComputerUse.ComputerUseToolFactory.CreateRegistry(Capture, Windows, Automation, Input, Processes, vision);

        Engine = new AgentEngine(Tools, Permissions, Router, Storage, Storage, Storage, () => Settings, Log);

        Voice = OperatingSystem.IsWindows()
            ? new Halloagen.Voice.WindowsVoiceService()
            : NullVoiceService.Instance;

        Chat = new ChatController(Engine, Storage, () => Settings, Log, Voice, Providers);
        Chat.Activity += line => Activity?.Invoke(line);

        // Voice access is permission-gated: without the toggle, the mic stays untouched.
        if (!Settings.EnableVoiceInput)
            Settings.Permissions.VoiceAccess = Settings.Permissions.VoiceAccess && Settings.EnableVoiceInput;

        Log.Log(LogLevel.Info, "app", $"Halloagen started. Data folder: {dataFolder}");
        return this;
    }

    public void SaveSettings()
    {
        Storage.Save(Settings);
        Log.Log(LogLevel.Info, "settings", "Settings saved.");
    }

    public void RaiseActivity(string line) => Activity?.Invoke(line);

    public void Dispose()
    {
        try { Chat.Dispose(); } catch { /* ignore */ }
        try { (Voice as IDisposable)?.Dispose(); } catch { /* ignore */ }
        try { Hotkeys.Dispose(); } catch { /* ignore */ }
        try { Automation.Dispose(); } catch { /* ignore */ }
        try { Database.Dispose(); } catch { /* ignore */ }
    }
}
