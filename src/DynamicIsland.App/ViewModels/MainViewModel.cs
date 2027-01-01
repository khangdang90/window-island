using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

/// <param name="key">Tên cố định để lưu vào cài đặt và dùng cho tham số --demo.</param>
public sealed class TabInfo(string key, string nameKey, string icon, string color, object content) : ObservableObject
{
    public string Key => key;
    public string Name => Lang.T(nameKey);
    public string Icon => icon;
    public string Color => color;
    public object Content => content;
    public void RefreshText() => OnPropertyChanged(nameof(Name));
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly AppData _data;

    public IslandState State { get; } = new();
    public MediaViewModel Media { get; }
    public NotesViewModel Notes { get; }
    public ClockViewModel Clock { get; }
    public AlarmsViewModel Alarms { get; }
    public StatsViewModel Stats { get; }
    public ShelfViewModel Shelf { get; }
    public SettingsViewModel Settings { get; }
    public IReadOnlyList<TabInfo> Tabs { get; }

    [ObservableProperty] public partial TabInfo SelectedTab { get; set; }
    /// <summary>Có nhạc và người dùng cho hiện nhạc trên island.</summary>
    public bool ShowMedia => Media.HasMedia && Settings.ShowMusic;
    public string? SaveError => _data.SaveError is { } error ? Lang.T("SaveFailed", error) : null;

    /// <summary>Chế độ --demo dùng số liệu mẫu nên không đo máy thật.</summary>
    internal bool IsDemo { get; init; }

    internal MainViewModel(AppData data, MediaService? media)
    {
        _data = data;
        Media = new(media);
        Notes = new(data);
        Clock = new(data);
        Alarms = new(data);
        Stats = new(data);
        Shelf = new(data);
        Settings = new(data);
        Tabs =
        [
            new("media", "TabMedia", "\uEC4F", "#FF8FB3", Media),
            new("notes", "TabNotes", "\uE70B", "#FFD76E", Notes),
            new("clock", "TabClock", "\uE787", "#FFB457", Clock),
            new("alarms", "TabAlarms", "\uE916", "#FF9478", Alarms),
            new("stats", "TabStats", "\uE9D9", "#4FE3B0", Stats),
            new("shelf", "TabShelf", "\uE8B7", "#6FB7FF", Shelf),
            new("settings", "TabSettings", "\uE713", "#B4C3DE", Settings),
        ];
        SelectedTab = Tabs.FirstOrDefault(t => t.Key == data.Settings.LastTab) ?? Tabs[0];

        data.SaveErrorChanged += () => OnPropertyChanged(nameof(SaveError));
        Settings.ClipboardChanged += Shelf.SetClipboardEnabled;
        Alarms.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Alarms.IsRinging)) State.SetAlert(Alarms.IsRinging);
        };
        Settings.LanguageChanged += RefreshText;
        State.Changed += TickVisible;
        Media.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Media.HasMedia)) OnPropertyChanged(nameof(ShowMedia));
        };
        Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Settings.ShowMusic)) OnPropertyChanged(nameof(ShowMedia));
        };
    }

    /// <summary>Viết lại mọi chữ do ViewModel ghép sau khi đổi ngôn ngữ.</summary>
    private void RefreshText()
    {
        foreach (var tab in Tabs) tab.RefreshText();
        Media.RefreshText();
        Notes.RefreshText();
        Alarms.RefreshText();
        Stats.RefreshText();
        Shelf.RefreshText();
        OnPropertyChanged(nameof(SaveError));
    }

    public void SelectTab(string key) => SelectedTab = Tabs.First(t => t.Key == key);

    partial void OnSelectedTabChanged(TabInfo value)
    {
        if (_data.Settings.LastTab == value.Key) return;
        _data.Settings.LastTab = value.Key;
        _data.SaveSettings();
    }

    [RelayCommand] private void Close() => State.Collapse();

    /// <summary>Những thứ chỉ hiện khi island mở: không cập nhật lúc thu gọn để đỡ tốn pin.</summary>
    private void TickVisible()
    {
        if (State.Mode == IslandMode.Collapsed) return;
        Media.Tick();
        if (!IsDemo) Stats.TickBattery();
    }

    public void Tick(DateTime utc)
    {
        Clock.Tick(utc);
        Alarms.Tick(utc);
        TickVisible();
        if (IsDemo) return;

        var watching = State.Mode == IslandMode.Expanded && SelectedTab.Content == Stats;
        if (Settings.ShowNetwork || watching || utc.Second % 10 == 0) Stats.Tick(watching); // không ai xem tốc độ thì 10 giây đo một lần, đủ để cộng data trong ngày
    }
}
