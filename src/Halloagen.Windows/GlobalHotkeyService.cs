namespace Halloagen.Windows;

[Flags]
public enum HotkeyModifiers : uint { None = 0, Alt = 1, Control = 2, Shift = 4, Win = 8 }

/// <summary>
/// Registers global hotkeys on a dedicated thread with its own message loop (RegisterHotKey needs
/// the registering thread to pump messages). Used for the emergency-stop shortcut and the
/// floating-assistant toggle. Handlers must marshal to the UI thread themselves.
/// </summary>
public sealed class GlobalHotkeyService : IDisposable
{
    private readonly List<(int Id, uint Modifiers, uint Vk)> _pending = new();
    private readonly List<(int Id, uint Modifiers, uint Vk)> _registered = new();
    private Thread? _thread;
    private volatile uint _threadId;

    /// <summary>Raised on the hotkey thread with the registered id.</summary>
    public event Action<int>? HotkeyPressed;

    public GlobalHotkeyService Add(int id, HotkeyModifiers modifiers, uint virtualKey)
    {
        _pending.Add((id, (uint)modifiers, virtualKey));
        return this;
    }

    public void Start()
    {
        if (_thread is not null) return;
        _thread = new Thread(RunLoop)
        {
            Name = "Halloagen.Hotkeys",
            IsBackground = true,
        };
        _thread.Start();
    }

    private void RunLoop()
    {
        _threadId = NativeMethods.GetCurrentThreadId();

        foreach (var (id, modifiers, vk) in _pending)
        {
            try
            {
                if (NativeMethods.RegisterHotKey(IntPtr.Zero, id, modifiers, vk))
                    _registered.Add((id, modifiers, vk));
            }
            catch { /* registration failure is survivable: the shortcut just won't fire */ }
        }

        while (NativeMethods.GetMessageW(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            if (msg.message == NativeMethods.WM_HOTKEY)
                HotkeyPressed?.Invoke((int)msg.wParam);
        }

        foreach (var (id, _, _) in _registered)
        {
            try { NativeMethods.UnregisterHotKey(IntPtr.Zero, id); } catch { /* ignore */ }
        }
    }

    public void Dispose()
    {
        if (_threadId != 0)
        {
            try { NativeMethods.PostThreadMessage(_threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero); } catch { /* ignore */ }
            _thread?.Join(1000);
        }
    }
}
