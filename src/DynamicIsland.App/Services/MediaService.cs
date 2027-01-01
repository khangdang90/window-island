using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace DynamicIsland.App.Services;

/// <summary>Trạng thái nhạc tại thời điểm <paramref name="ReadAt"/>.</summary>
public sealed record MediaState(
    string Title, string Artist, string Source, ImageSource? Cover,
    bool IsPlaying, bool CanToggle, bool CanNext, bool CanPrevious,
    TimeSpan Position, TimeSpan Duration, double Rate, DateTimeOffset ReadAt)
{
    /// <summary>Windows chỉ báo vị trí thỉnh thoảng, nên khi đang phát phải tự cộng thời gian trôi qua.</summary>
    public TimeSpan PositionAt(DateTimeOffset now)
    {
        var position = IsPlaying ? Position + (now - ReadAt) * Rate : Position;
        return position < TimeSpan.Zero ? TimeSpan.Zero : position > Duration ? Duration : position;
    }
}

/// <summary>Đọc và điều khiển app đang phát nhạc, giống bảng media của Windows 11.</summary>
internal sealed class MediaService(Dispatcher dispatcher)
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private Session? _session;
    private int _version;
    private bool _queued;
    private (string Key, ImageSource Image)? _cover;

    public event Action<MediaState?>? Changed;

    public async Task StartAsync()
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _manager.CurrentSessionChanged += (_, _) => dispatcher.BeginInvoke(Attach);
        Attach();
    }

    private void Attach()
    {
        try
        {
            if (_session is not null)
            {
                _session.MediaPropertiesChanged -= OnMediaChanged;
                _session.PlaybackInfoChanged -= OnPlaybackChanged;
                _session.TimelinePropertiesChanged -= OnTimelineChanged;
            }
        }
        catch (Exception e) when (IsSessionGone(e)) { /* app cũ đã đóng thì không còn gì để gỡ */ }

        _session = null;
        _cover = null;
        try
        {
            _session = _manager!.GetCurrentSession();
            if (_session is not null)
            {
                _session.MediaPropertiesChanged += OnMediaChanged;
                _session.PlaybackInfoChanged += OnPlaybackChanged;
                _session.TimelinePropertiesChanged += OnTimelineChanged;
            }
        }
        catch (Exception e) when (IsSessionGone(e)) { _session = null; } // chờ Windows báo nguồn nhạc kế tiếp
        QueueRefresh();
    }

    private void OnMediaChanged(Session s, MediaPropertiesChangedEventArgs e) => dispatcher.BeginInvoke(QueueRefresh);
    private void OnPlaybackChanged(Session s, PlaybackInfoChangedEventArgs e) => dispatcher.BeginInvoke(QueueRefresh);
    private void OnTimelineChanged(Session s, TimelinePropertiesChangedEventArgs e) => dispatcher.BeginInvoke(QueueRefresh);

    /// <summary>Đổi bài làm Windows bắn nhiều sự kiện liền nhau; gộp chúng thành một lần đọc.</summary>
    private async void QueueRefresh()
    {
        if (_queued) return;
        _queued = true;
        await Task.Delay(80);
        _queued = false;

        var version = ++_version;
        MediaState? state;
        try { state = _session is null ? null : await ReadAsync(_session); }
        catch (Exception e) when (IsSessionGone(e)) { state = null; }

        if (version == _version) Changed?.Invoke(state); // bỏ kết quả cũ về muộn
    }

    private async Task<MediaState?> ReadAsync(Session session)
    {
        var media = await session.TryGetMediaPropertiesAsync();
        var playback = session.GetPlaybackInfo();
        var timeline = session.GetTimelineProperties();
        if (media is null || playback is null || string.IsNullOrWhiteSpace(media.Title)) return null;

        var controls = playback.Controls;
        return new MediaState(
            media.Title, media.Artist, SourceName(session.SourceAppUserModelId), await ReadCoverAsync(media),
            playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
            controls.IsPlayPauseToggleEnabled || controls.IsPlayEnabled || controls.IsPauseEnabled,
            controls.IsNextEnabled, controls.IsPreviousEnabled,
            timeline.Position - timeline.StartTime, timeline.EndTime - timeline.StartTime,
            playback.PlaybackRate ?? 1, timeline.LastUpdatedTime);
    }

    private async Task<ImageSource?> ReadCoverAsync(GlobalSystemMediaTransportControlsSessionMediaProperties media)
    {
        if (media.Thumbnail is null) return null;
        var key = $"{media.Title}\n{media.Artist}\n{media.AlbumTitle}";
        if (_cover is { } cached && cached.Key == key) return cached.Image;
        try
        {
            using var source = await media.Thumbnail.OpenReadAsync();
            using var stream = source.AsStreamForRead();
            var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            buffer.Position = 0;

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 320;
            image.StreamSource = buffer;
            image.EndInit();
            image.Freeze();
            _cover = (key, image);
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException || IsSessionGone(e))
        {
            return null; // ảnh bìa hỏng thì vẫn hiện tên bài
        }
    }

    public Task ToggleAsync() => SendAsync(async s =>
    {
        if (s.GetPlaybackInfo().Controls.IsPlayPauseToggleEnabled) await s.TryTogglePlayPauseAsync();
        else if (s.GetPlaybackInfo().Controls.IsPauseEnabled) await s.TryPauseAsync();
        else await s.TryPlayAsync();
    });

    public Task NextAsync() => SendAsync(async s => await s.TrySkipNextAsync());
    public Task PreviousAsync() => SendAsync(async s => await s.TrySkipPreviousAsync());

    private async Task SendAsync(Func<Session, Task> action)
    {
        if (_session is null) return;
        try { await action(_session); }
        catch (Exception e) when (IsSessionGone(e)) { QueueRefresh(); }
    }

    /// <summary>App nhạc có thể đóng đúng lúc đang hỏi nó; WinRT báo việc đó bằng lỗi COM.</summary>
    private static bool IsSessionGone(Exception e) =>
        e is COMException or UnauthorizedAccessException or InvalidOperationException or FileNotFoundException;

    /// <summary>"Spotify.exe" hoặc "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify" → "Spotify".</summary>
    private static string SourceName(string? id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        var name = id[(id.LastIndexOf('!') + 1)..];
        name = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
        return name.Length == 0 ? "" : char.ToUpperInvariant(name[0]) + name[1..];
    }
}
