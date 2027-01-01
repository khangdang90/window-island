using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

public sealed record UsageRow(string Day, string Up, string Down, string Total);

public sealed partial class StatsViewModel : ObservableObject
{
    private const int SaveEveryMs = 5 * 60 * 1000;
    private readonly AppData _data;
    private readonly SystemStatsService _service = new();
    private bool _reading;
    private Battery _battery;
    private SystemStats? _stats;
    private Hardware? _hardware;
    private Guid? _mode;
    private bool _unsaved;
    private long _savedTick = Environment.TickCount64;

    [ObservableProperty] public partial double Cpu { get; private set; }
    [ObservableProperty] public partial string CpuText { get; private set; } = "…";
    [ObservableProperty] public partial double Gpu { get; private set; }
    [ObservableProperty] public partial string GpuText { get; private set; } = "…";
    [ObservableProperty] public partial string MachineHeat { get; private set; } = "…";
    [ObservableProperty] public partial string ProcessorHeat { get; private set; } = "…";
    [ObservableProperty] public partial double Memory { get; private set; }
    [ObservableProperty] public partial string MemoryText { get; private set; } = "…";
    [ObservableProperty] public partial string MemoryDetail { get; private set; } = "";
    [ObservableProperty] public partial string Down { get; private set; } = "…";
    [ObservableProperty] public partial string Up { get; private set; } = "…";
    [ObservableProperty] public partial double BatteryLevel { get; private set; }
    [ObservableProperty] public partial string BatteryText { get; private set; } = "";
    [ObservableProperty] public partial string BatteryDetail { get; private set; } = "";
    [ObservableProperty] public partial bool HasBattery { get; private set; }

    [ObservableProperty] public partial UsageRow Today { get; private set; } = null!;
    [ObservableProperty] public partial bool ShowsLog { get; private set; }
    /// <summary>Các ngày trước hôm nay, mới nhất đứng đầu.</summary>
    [ObservableProperty] public partial IReadOnlyList<UsageRow> Log { get; private set; } = [];

    public bool HasPowerMode => _mode is not null;
    public bool IsAuto { get => _mode == PowerMode.Auto; set { if (value) SetMode(PowerMode.Auto); } }
    public bool IsQuiet { get => _mode == PowerMode.Quiet; set { if (value) SetMode(PowerMode.Quiet); } }
    public bool IsStrong { get => _mode == PowerMode.Strong; set { if (value) SetMode(PowerMode.Strong); } }

    private void SetMode(Guid mode)
    {
        PowerMode.Set(mode);
        ShowPowerMode();
    }

    /// <summary>Đọc lại từ Windows, vì người dùng có thể đổi trong Settings hoặc máy không nhận mức vừa chọn.</summary>
    internal void ShowPowerMode()
    {
        _mode = PowerMode.Read();
        OnPropertyChanged(nameof(HasPowerMode));
        OnPropertyChanged(nameof(IsAuto));
        OnPropertyChanged(nameof(IsQuiet));
        OnPropertyChanged(nameof(IsStrong));
    }

    internal StatsViewModel(AppData data)
    {
        _data = data;
        ShowUsage();
    }

    [RelayCommand]
    private void ToggleLog()
    {
        ShowUsage();
        ShowsLog = !ShowsLog;
    }

    private void ShowUsage()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        Today = Row(_data.Usage.On(today));
        var log = _data.Usage.Days.Where(d => d.Day < today).Select(Row).ToList();
        if (!log.SequenceEqual(Log)) Log = log; // giữ nguyên danh sách để không mất chỗ đang cuộn
    }

    private static UsageRow Row(DayUsage usage) =>
        new(Texts.ShortDay(usage.Day.ToDateTime(default)), Texts.Size(usage.Up), Texts.Size(usage.Down), Texts.Size(usage.Up + usage.Down));

    /// <summary>Lưu lượng data vừa đếm. Gọi khi thoát app; lúc đang chạy thì 5 phút mới lưu một lần để đỡ ghi đĩa.</summary>
    public void Flush()
    {
        _savedTick = Environment.TickCount64;
        if (_unsaved && _data.SaveUsage()) _unsaved = false;
    }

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
        if (_hardware is not null) Show(_hardware);
        ShowUsage();
    }

    /// <summary>Đọc danh sách card mạng có thể mất vài chục ms nên chạy ở luồng nền.</summary>
    public async void Tick(bool withHardware)
    {
        if (_reading) return;
        _reading = true;
        if (withHardware) ShowPowerMode();
        try
        {
            var stats = await Task.Run(() => _service.Read(withHardware));
            Show(stats);
            _data.Usage.Add(DateOnly.FromDateTime(DateTime.Now), stats.DownBytes, stats.UpBytes);
            _unsaved |= stats.DownBytes + stats.UpBytes > 0;
            ShowUsage();
            if (Environment.TickCount64 - _savedTick > SaveEveryMs) Flush();
        }
        catch (System.Net.NetworkInformation.NetworkInformationException) { /* card mạng vừa bị rút, lần đo sau sẽ đúng */ }
        finally { _reading = false; }
    }

    private void Show(Hardware hardware)
    {
        _hardware = hardware;
        Gpu = (hardware.GpuPercent ?? 0) / 100;
        GpuText = hardware.GpuPercent is { } gpu ? $"{gpu:0}%" : Lang.T("None");
        MachineHeat = hardware.MachineCelsius is { } machine ? $"{machine:0}°C" : Lang.T("None");
        ProcessorHeat = hardware.ProcessorCelsius is { } processor ? $"≈ {processor:0}°C" : Lang.T("None");
    }

    internal void Show(SystemStats stats)
    {
        _stats = stats;
        Cpu = stats.CpuPercent / 100;
        CpuText = $"{stats.CpuPercent:0}%";
        if (stats.Hardware is not null) Show(stats.Hardware);
        Memory = stats.MemoryPercent / 100;
        MemoryText = $"{stats.MemoryPercent:0}%";
        MemoryDetail = string.Create(Lang.Numbers, $"{stats.MemoryUsedGb:0.0} / {stats.MemoryTotalGb:0.0} GB");
        Down = Texts.Speed(stats.DownBytesPerSecond);
        Up = Texts.Speed(stats.UpBytesPerSecond);
    }
}
