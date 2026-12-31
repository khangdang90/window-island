using System.IO;
using System.Media;
using System.Windows.Threading;

namespace DynamicIsland.App.Services;

/// <summary>Chuông báo có sẵn của Windows, lặp tối đa 30 giây.</summary>
internal sealed class AlarmSound
{
    private readonly DispatcherTimer _limit = new() { Interval = TimeSpan.FromSeconds(30) };
    private SoundPlayer? _player;

    public AlarmSound() => _limit.Tick += (_, _) => Stop();

    public void Start()
    {
        Stop();
        try
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            _player = new SoundPlayer(Path.Combine(windows, "Media", "Alarm01.wav"));
            _player.PlayLooping();
            _limit.Start();
        }
        catch (Exception e) when (e is IOException or InvalidOperationException)
        {
            _player = null;
            SystemSounds.Exclamation.Play();
        }
    }

    public void Stop()
    {
        _limit.Stop();
        _player?.Stop();
        _player?.Dispose();
        _player = null;
    }
}
