using CommunityToolkit.Mvvm.ComponentModel;
using DynamicIsland.App.Services;

namespace DynamicIsland.App.ViewModels;

public sealed partial class StatsViewModel : ObservableObject
{
    private readonly SystemStatsService _service = new();
    private bool _reading;
    private Battery _battery;
    private SystemStats? _stats;

    [ObservableProperty] public partial double Cpu { get; private set; }
    [ObservableProperty] public partial string CpuText { get; private set; } = "…";
    [ObservableProperty] public partial double Memory { get; private set; }
    [ObservableProperty] public partial string MemoryText { get; private set; } = "…";
    [ObservableProperty] public partial string MemoryDetail { get; private set; } = "";
    [ObservableProperty] public partial string Down { get; private set; } = "…";
    [ObservableProperty] public partial string Up { get; private set; } = "…";
    [ObservableProperty] public partial double BatteryLevel { get; private set; }
    [ObservableProperty] public partial string BatteryText { get; private set; } = "";
    [ObservableProperty] public partial string BatteryDetail { get; private set; } = "";
    [ObservableProperty] public partial bool HasBattery { get; private set; }

    public void TickBattery() => Show(SystemStatsService.ReadBattery());

    internal void Show(Battery battery)
    {
        _battery = battery;
        HasBattery = battery.Percent is not null;
        BatteryLevel = (battery.Percent ?? 0) / 100.0;
        BatteryText = HasBattery ? $"{battery.Percent}%" : Lang.T("None");
        BatteryDetail = Lang.T(!HasBattery ? "NoBattery" : battery.Charging ? "Charging" : "OnBattery");
    }

    public void RefreshText()
    {
        Show(_battery);
        if (_stats is not null) Show(_stats);
    }

    public void Pause() { if (!_reading) _service.Reset(); }

    /// <summary>Đọc danh sách card mạng có thể mất vài chục ms nên chạy ở luồng nền.</summary>
    public async void Tick()
    {
        if (_reading) return;
        _reading = true;
        try { Show(await Task.Run(_service.Read)); }
        catch (System.Net.NetworkInformation.NetworkInformationException) { /* card mạng vừa bị rút, lần đo sau sẽ đúng */ }
        finally { _reading = false; }
    }

    internal void Show(SystemStats stats)
    {
        _stats = stats;
        Cpu = stats.CpuPercent / 100;
        CpuText = $"{stats.CpuPercent:0}%";
        Memory = stats.MemoryPercent / 100;
        MemoryText = $"{stats.MemoryPercent:0}%";
        MemoryDetail = string.Create(Lang.Numbers, $"{stats.MemoryUsedGb:0.0} / {stats.MemoryTotalGb:0.0} GB");
        Down = Texts.Speed(stats.DownBytesPerSecond);
        Up = Texts.Speed(stats.UpBytesPerSecond);
    }
}
