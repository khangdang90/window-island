using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;

namespace DynamicIsland.App.ViewModels;

public sealed partial class MediaViewModel : ObservableObject
{
    private readonly MediaService? _service;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMedia), nameof(IsPlaying), nameof(HasTimeline), nameof(ToggleIcon), nameof(ToggleName))]
    [NotifyCanExecuteChangedFor(nameof(ToggleCommand), nameof(NextCommand), nameof(PreviousCommand))]
    public partial MediaState? State { get; private set; }

    [ObservableProperty] public partial string PositionText { get; private set; } = "";
    [ObservableProperty] public partial string DurationText { get; private set; } = "";
    [ObservableProperty] public partial double Progress { get; private set; }

    private bool _unavailable;
    public string EmptyText => Lang.T(_unavailable ? "MediaUnavailable" : "MediaHint");

    public bool HasMedia => State is not null;
    public bool IsPlaying => State?.IsPlaying == true;
    public bool HasTimeline => State?.Duration > TimeSpan.Zero;
    public string ToggleIcon => IsPlaying ? "\uE769" : "\uE768";
    public string ToggleName => Lang.T(IsPlaying ? "Pause" : "Play");

    internal MediaViewModel(MediaService? service)
    {
        _service = service;
        if (service is not null) service.Changed += Show;
    }

    internal void Show(MediaState? state)
    {
        State = state;
        Tick();
    }

    /// <summary>Windows không cho đọc thông tin nhạc.</summary>
    internal void ShowUnavailable()
    {
        _unavailable = true;
        OnPropertyChanged(nameof(EmptyText));
    }

    public void RefreshText()
    {
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(ToggleName));
    }

    public void Tick()
    {
        if (State is null || !HasTimeline) return;
        var position = State.PositionAt(DateTimeOffset.Now);
        PositionText = Texts.Track(position);
        DurationText = Texts.Track(State.Duration);
        Progress = position / State.Duration;
    }

    [RelayCommand(CanExecute = nameof(CanToggle))] private Task Toggle() => _service?.ToggleAsync() ?? Task.CompletedTask;
    [RelayCommand(CanExecute = nameof(CanNext))] private Task Next() => _service?.NextAsync() ?? Task.CompletedTask;
    [RelayCommand(CanExecute = nameof(CanPrevious))] private Task Previous() => _service?.PreviousAsync() ?? Task.CompletedTask;
    private bool CanToggle => State?.CanToggle == true;
    private bool CanNext => State?.CanNext == true;
    private bool CanPrevious => State?.CanPrevious == true;
}
