using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace MyMediaWallpaper;

// Windows-specific integration, independent of playback and selection logic.
internal sealed class GlobalHotkey : IDisposable
{
    private const int HotkeyId = 1;
    private const int WmHotkey = 0x0312;
    private readonly HwndSource source;
    private readonly Action action;
    private bool registered;

    public GlobalHotkey(HwndSource source, Action action)
    {
        this.source = source;
        this.action = action;
        if (!RegisterHotKey(source.Handle, HotkeyId, 0x0002 | 0x0001 | 0x4000, 0x4D))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        registered = true;
        source.AddHook(HandleMessage);
    }

    private IntPtr HandleMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam == (IntPtr)HotkeyId)
        {
            action();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (!registered) return;
        UnregisterHotKey(source.Handle, HotkeyId);
        source.RemoveHook(HandleMessage);
        registered = false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);
}
