using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Application = System.Windows.Application;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace MyMediaWallpaper;

public partial class MainWindow : Window
{
    private readonly VideoPool pool = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyMediaWallpaper", "videos.json"));
    private readonly DispatcherTimer positionTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private Queue<string> candidates = new();
    private WallpaperWindow? wallpaper;
    private IntPtr nativeHost;
    private GlobalHotkey? hotkey;
    private bool muted = true;
    private bool poolReady;
    private bool initialized;
    private bool exiting;

    public MainWindow()
    {
        InitializeComponent();
        positionTimer.Tick += (_, _) => { if (wallpaper != null) PositionText.Text = $"Позиция: {wallpaper.Position:mm\\:ss}"; };
        Loaded += (_, _) => LoadPool();
    }

    internal void InitializeHidden() => LoadPool();

    internal void CloseForExit()
    {
        exiting = true;
        Close();
    }

    private void ShowError(string message)
    {
        StatusText.Text = message;
        if (Application.Current is App app) app.NotifyError(message);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        try
        {
            var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)
                ?? throw new InvalidOperationException("Не удалось получить окно для горячей клавиши.");
            hotkey = new GlobalHotkey(source, ToggleMute);
        }
        catch (Exception ex)
        {
            HotkeyText.Text = "Не удалось зарегистрировать Ctrl+Alt+M: " + ex.Message;
            if (Application.Current is App app) app.NotifyError(HotkeyText.Text);
        }
    }

    private void ToggleMute()
    {
        muted = !muted;
        if (wallpaper != null) wallpaper.IsMuted = muted;
        SoundText.Text = muted ? "Звук: выключен" : "Звук: включён";
    }

    private void LoadPool()
    {
        if (initialized) return;
        initialized = true;
        try
        {
            pool.Load();
            poolReady = true;
            RefreshList();
            if (pool.Files.Count > 0) StartRandom();
            else if (!IsVisible && Application.Current is App app) app.NotifyError("Добавьте видео в список через меню значка в трее.");
        }
        catch (Exception ex)
        {
            AddButton.IsEnabled = RemoveButton.IsEnabled = false;
            ShowError("Не удалось загрузить список видео. Он не будет перезаписан: " + ex.Message);
        }
    }

    private void RefreshList()
    {
        VideoList.ItemsSource = null;
        VideoList.ItemsSource = pool.Files.ToArray();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (!poolReady) return;
        var dialog = new OpenFileDialog { Title = "Добавить видео", Filter = "Видео|*.mp4;*.m4v;*.wmv;*.avi;*.mov|Все файлы|*.*", Multiselect = true, CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            int added = 0;
            foreach (var path in dialog.FileNames) if (pool.Add(path)) added++;
            pool.Save();
            RefreshList();
            StatusText.Text = added > 0 ? $"Добавлено видео: {added}." : "Эти видео уже есть в списке.";
        }
        catch (Exception ex) { RecoverPoolAfterSaveError(ex); }
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (!poolReady || VideoList.SelectedItems.Count == 0) return;
        try
        {
            foreach (string path in VideoList.SelectedItems.Cast<string>().ToArray()) pool.Remove(path);
            pool.Save();
            RefreshList();
            StatusText.Text = "Видео удалено из списка. Файлы на диске сохранены.";
        }
        catch (Exception ex) { RecoverPoolAfterSaveError(ex); }
    }

    private void RecoverPoolAfterSaveError(Exception error)
    {
        try { pool.Load(); RefreshList(); }
        catch { poolReady = false; AddButton.IsEnabled = RemoveButton.IsEnabled = false; }
        StatusText.Text = "Не удалось сохранить список: " + error.Message;
    }

    private void Start_Click(object sender, RoutedEventArgs e) => StartRandom();

    private void StartRandom()
    {
        if (!poolReady) return;
        candidates = new Queue<string>(pool.AvailableInRandomOrder());
        if (candidates.Count == 0)
        {
            ShowError(pool.Files.Count == 0 ? "Добавьте видео в список." : "Файлы из списка недоступны. Проверьте их расположение.");
            return;
        }
        StopPlayback();
        PlayNext();
    }

    private void PlayNext()
    {
        while (candidates.Count > 0 && (!pool.Files.Contains(candidates.Peek()) || !File.Exists(candidates.Peek()))) candidates.Dequeue();
        if (candidates.Count == 0) { ShowError("Не удалось воспроизвести доступные видео из списка."); return; }
        var path = candidates.Dequeue();
        var candidate = new WallpaperWindow();
        candidate.Opened += () =>
        {
            if (wallpaper != candidate) return;
            candidates.Clear();
            StatusText.Text = "Воспроизводится: " + Path.GetFileName(path);
        };
        candidate.Failed += _ => Dispatcher.BeginInvoke(() =>
        {
            if (wallpaper != candidate) return;
            StopPlayback();
            PlayNext();
        });
        try
        {
            candidate.Show();
            nativeHost = DesktopLayer.Attach(new WindowInteropHelper(candidate).Handle);
            wallpaper = candidate;
            candidate.IsMuted = muted;
        }
        catch (Exception ex)
        {
            if (wallpaper == candidate) StopPlayback(); else candidate.Close();
            candidates.Clear();
            ShowError("Ошибка запуска видеообоев: " + ex.Message);
            return;
        }
        try
        {
            candidate.Play(path);
            positionTimer.Start();
            StatusText.Text = "Открываем: " + Path.GetFileName(path);
        }
        catch
        {
            StopPlayback();
            PlayNext();
        }
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        candidates.Clear();
        StopPlayback();
        StatusText.Text = "Воспроизведение остановлено.";
    }

    private void StopPlayback()
    {
        positionTimer.Stop();
        var old = wallpaper;
        wallpaper = null;
        old?.Close();
        DesktopLayer.DestroyHost(nativeHost);
        nativeHost = IntPtr.Zero;
        PositionText.Text = "";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel) return;
        if (!exiting)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        hotkey?.Dispose(); hotkey = null;
    }
    protected override void OnClosed(EventArgs e) { candidates.Clear(); StopPlayback(); base.OnClosed(e); }
}
