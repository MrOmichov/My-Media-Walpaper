using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace MyMediaWallpaper;

public partial class App : Application
{
    private Mutex? instanceMutex;
    private Forms.NotifyIcon? trayIcon;
    private Forms.ContextMenuStrip? trayMenu;
    private Drawing.Icon? applicationIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        var userId = WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
        instanceMutex = new Mutex(true, @"Global\MyMediaWallpaper-" + userId, out bool created);
        if (!created)
        {
            if (!e.Args.Any(arg => string.Equals(arg, "--startup", StringComparison.OrdinalIgnoreCase)))
                MessageBox.Show("My Media Wallpaper уже запущено. Откройте настройки через значок в системном трее.", "My Media Wallpaper", MessageBoxButton.OK, MessageBoxImage.Information);
            instanceMutex.Dispose();
            instanceMutex = null;
            Shutdown();
            return;
        }
        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        trayMenu = new Forms.ContextMenuStrip();
        trayMenu.Items.Add("Открыть", null, (_, _) => ShowSettings());
        trayMenu.Items.Add("Выход", null, (_, _) => ExitApplication());
        applicationIcon = Environment.ProcessPath is { } executable ? Drawing.Icon.ExtractAssociatedIcon(executable) : null;
        trayIcon = new Forms.NotifyIcon
        {
            Icon = applicationIcon ?? Drawing.SystemIcons.Application,
            Text = "My Media Wallpaper",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        trayIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left) ShowSettings();
        };

        if (e.Args.Any(arg => string.Equals(arg, "--startup", StringComparison.OrdinalIgnoreCase)))
        {
            // Create a message target for the global shortcut without showing the window.
            new WindowInteropHelper(window).EnsureHandle();
            window.InitializeHidden();
        }
        else window.Show();
    }

    private void ShowSettings()
    {
        if (MainWindow is not MainWindow window) return;
        if (!window.IsVisible) window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    internal void NotifyError(string message)
    {
        if (MainWindow?.IsVisible == false && trayIcon != null)
            trayIcon.ShowBalloonTip(5000, "My Media Wallpaper", message, Forms.ToolTipIcon.Warning);
    }

    private void ExitApplication()
    {
        if (MainWindow is MainWindow window) window.CloseForExit();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); }
        trayMenu?.Dispose();
        applicationIcon?.Dispose();
        if (instanceMutex != null) { instanceMutex.ReleaseMutex(); instanceMutex.Dispose(); }
        base.OnExit(e);
    }
}
