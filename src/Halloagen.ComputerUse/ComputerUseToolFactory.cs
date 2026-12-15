using Halloagen.Agent;
using Halloagen.Windows;

namespace Halloagen.ComputerUse;

/// <summary>Wires every computer-use tool to the Windows services; called once by the app composition root.</summary>
public static class ComputerUseToolFactory
{
    public static ToolRegistry CreateRegistry(
        ScreenCaptureService capture,
        WindowService windows,
        UiAutomationService automation,
        InputSimulator input,
        ProcessService processes,
        IVisionBridge vision)
    {
        var registry = new ToolRegistry();

        // screen
        registry.Register(new ScreenCaptureTool(capture));
        registry.Register(new ScreenCaptureWindowTool(capture, windows));
        registry.Register(new ScreenDescribeTool(capture, vision));

        // windows
        registry.Register(new WindowsListTool(windows));
        registry.Register(new WindowsFocusTool(windows));
        registry.Register(new WindowStateTool(windows));

        // UI automation
        registry.Register(new UiInspectTool(windows, automation));
        registry.Register(new UiClickTool(windows, automation));
        registry.Register(new UiSetTextTool(windows, automation));
        registry.Register(new UiReadTextTool(windows, automation));

        // input
        registry.Register(new KeyboardTypeTool(input));
        registry.Register(new KeyboardPressTool(input));
        registry.Register(new MouseClickTool(input));
        registry.Register(new MouseScrollTool(input));
        registry.Register(new ClipboardSetTool());
        registry.Register(new ClipboardGetTool());

        // files
        registry.Register(new FilesSearchTool());
        registry.Register(new FilesReadTool());
        registry.Register(new FilesWriteTool());
        registry.Register(new FilesCreateFolderTool());
        registry.Register(new FilesMoveTool());
        registry.Register(new FilesRenameTool());
        registry.Register(new FilesDeleteTool());

        // apps + browser
        registry.Register(new AppsLaunchTool(processes));
        registry.Register(new AppsListTool(processes));
        registry.Register(new BrowserOpenTool(processes));

        return registry;
    }
}
