using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MyMediaWallpaper;

internal sealed class WallpaperWindow : Window
{
    private readonly MediaElement media = new()
    {
        LoadedBehavior = MediaState.Manual,
        UnloadedBehavior = MediaState.Manual,
        IsMuted = true,
        Stretch = Stretch.UniformToFill
    };

    public event Action? Opened;
    public event Action<string>? Failed;
    public TimeSpan Position => media.Position;
    public bool IsMuted { get => media.IsMuted; set => media.IsMuted = value; }

    public WallpaperWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        IsHitTestVisible = false;
        Background = Brushes.Black;
        Content = media;
        media.MediaOpened += (_, _) =>
        {
            if (media.NaturalVideoWidth == 0 || media.NaturalVideoHeight == 0) Failed?.Invoke("В файле нет видеодорожки.");
            else Opened?.Invoke();
        };
        media.MediaFailed += (_, e) => Failed?.Invoke(e.ErrorException?.Message ?? "неизвестная ошибка медиа");
        media.MediaEnded += (_, _) => { media.Position = TimeSpan.Zero; media.Play(); };
    }

    public void Play(string path)
    {
        media.Source = new Uri(path, UriKind.Absolute);
        media.Play();
    }

    protected override void OnClosed(EventArgs e)
    {
        media.Close();
        base.OnClosed(e);
    }
}
