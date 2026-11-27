using System.Security.Principal;
using System.Threading;
using System.Windows;

namespace MyMediaWallpaper;

public partial class App : Application
{
    private Mutex? instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        var userId = WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
        instanceMutex = new Mutex(true, @"Global\MyMediaWallpaper-" + userId, out bool created);
        if (!created)
        {
            MessageBox.Show("My Media Wallpaper уже запущено.", "My Media Wallpaper", MessageBoxButton.OK, MessageBoxImage.Information);
            instanceMutex.Dispose();
            instanceMutex = null;
            Shutdown();
            return;
        }
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (instanceMutex != null) { instanceMutex.ReleaseMutex(); instanceMutex.Dispose(); }
        base.OnExit(e);
    }
}
