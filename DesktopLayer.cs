using System.ComponentModel;
using System.Runtime.InteropServices;
namespace MyMediaWallpaper;
internal static class DesktopLayer
{
    private const int GwlStyle = -16, WsChild = 0x40000000, WsPopup = unchecked((int)0x80000000);
    private delegate bool EnumCallback(IntPtr window, IntPtr parameter);
    public static IntPtr Attach(IntPtr window)
    {
        var progman = FindWindow("Progman", null);
        if (progman == IntPtr.Zero) throw new InvalidOperationException("Explorer не найден.");
        // The message and WorkerW layout are undocumented and may change.
        SendMessageTimeout(progman, 0x052C, new IntPtr(13), new IntPtr(1), 2, 1000, out _);
        var shellView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        bool raised = (GetWindowLong(progman, -20) & 0x00200000) != 0 && shellView != IntPtr.Zero;
        IntPtr host = IntPtr.Zero;
        EnumWindows((top, _) =>
        {
            if (FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero) return true;
            host = FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
            return false;
        }, IntPtr.Zero);
        if (raised) host = progman;
        if (host == IntPtr.Zero) throw new InvalidOperationException("Подходящий слой WorkerW не найден; эта конфигурация Explorer пока не поддержана.");
        IntPtr nativeHost = IntPtr.Zero;
        try
        {
            if (raised)
            {
                nativeHost = CreateWindowEx(0x00080020, "STATIC", "", WsChild | 0x10000000, 0, 0, GetSystemMetrics(0), GetSystemMetrics(1), progman, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (nativeHost == IntPtr.Zero) throw new InvalidOperationException("CreateWindowEx: " + new Win32Exception(Marshal.GetLastPInvokeError()).Message);
                if (!SetLayeredWindowAttributes(nativeHost, 0, 255, 2)) throw new Win32Exception(Marshal.GetLastPInvokeError(), "SetLayeredWindowAttributes");
                if (!SetWindowPos(nativeHost, shellView, 0, 0, GetSystemMetrics(0), GetSystemMetrics(1), 0x0010)) throw new Win32Exception(Marshal.GetLastPInvokeError(), "SetWindowPos (host)");
                host = nativeHost;
            }
            var style = GetWindowLong(window, GwlStyle);
            SetWindowLong(window, GwlStyle, (style & ~WsPopup) | WsChild);
            Marshal.SetLastPInvokeError(0);
            var previous = SetParent(window, host);
            var error = Marshal.GetLastPInvokeError();
            if (previous == IntPtr.Zero && error != 0) throw new Win32Exception(error, "SetParent");
            // Recalculate the non-client frame after changing the window style.
            if (!SetWindowPos(window, IntPtr.Zero, 0, 0, GetSystemMetrics(0), GetSystemMetrics(1), 0x0034)) throw new Win32Exception(Marshal.GetLastPInvokeError(), "SetWindowPos");
            return nativeHost;
        }
        catch { DestroyHost(nativeHost); throw; }
    }
    public static void DestroyHost(IntPtr host) { if (host != IntPtr.Zero) DestroyWindow(host); }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr CreateWindowEx(int exStyle, string className, string title, int style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string className, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? title);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumCallback callback, IntPtr parameter);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)] private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetLayeredWindowAttributes(IntPtr window, uint colorKey, byte alpha, uint flags);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
}
