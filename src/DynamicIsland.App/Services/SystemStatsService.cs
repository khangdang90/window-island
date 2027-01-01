using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace DynamicIsland.App.Services;

public sealed record SystemStats(
    double CpuPercent, double MemoryPercent, double MemoryUsedGb, double MemoryTotalGb,
    double DownBytesPerSecond, double UpBytesPerSecond,
    long DownBytes = 0, long UpBytes = 0, Hardware? Hardware = null);

/// <param name="Percent">null khi máy không có pin.</param>
public readonly record struct Battery(int? Percent, bool Charging);

/// <summary>Đo CPU và mạng bằng hiệu số giữa hai lần gọi, nên lần gọi đầu tiên cho kết quả 0.</summary>
internal sealed class SystemStatsService
{
    private readonly HardwareCounters _hardware = new();
    private (long Idle, long Total)? _cpu;
    private readonly Dictionary<string, (long Down, long Up)> _bytes = [];
    private List<NetworkInterface> _adapters = [];
    private long _networkTick, _adaptersTick;

    /// <param name="withHardware">Đọc cả GPU và nhiệt độ. Tốn hơn các số khác nên chỉ đọc khi có người xem.</param>
    public SystemStats Read(bool withHardware)
    {
        Hardware? hardware = null;
        if (withHardware) hardware = _hardware.Read();
        else _hardware.Close();

        double cpu = 0;

        Native.GetSystemTimes(out var idle, out var kernel, out var user);
        var total = kernel + user; // thời gian kernel đã gồm cả idle
        if (_cpu is { } c && total > c.Total)
            cpu = Math.Clamp(100.0 * (1 - (double)(idle - c.Idle) / (total - c.Total)), 0, 100);
        _cpu = (idle, total);

        var (down, up, seconds) = ReadNetwork();

        var memory = new Native.MemoryStatus { Length = (uint)Marshal.SizeOf<Native.MemoryStatus>() };
        Native.GlobalMemoryStatusEx(ref memory);
        const double gb = 1024.0 * 1024 * 1024;
        return new SystemStats(cpu, memory.Load, (memory.TotalPhys - memory.AvailPhys) / gb, memory.TotalPhys / gb,
            seconds > 0 ? down / seconds : 0, seconds > 0 ? up / seconds : 0, down, up, hardware);
    }

    public static Battery ReadBattery()
    {
        if (Native.GetSystemPowerStatus(out var power) == 0) return default;
        var missing = (power.BatteryFlag & 128) != 0 || power.BatteryPercent > 100;
        return missing ? default : new Battery(power.BatteryPercent, power.AcLine == 1);
    }

    /// <summary>
    /// Tính riêng từng card rồi mới cộng: card vừa cắm hoặc VPN vừa bật mang theo tổng số byte cũ,
    /// nếu cộng dồn trước sẽ hiện ra một cú nhảy tốc độ không có thật.
    /// </summary>
    private (long Down, long Up, double Seconds) ReadNetwork()
    {
        var tick = Environment.TickCount64;
        if (_adapters.Count == 0 || tick - _adaptersTick > 5000)
        {
            _adapters = FindAdapters(); // liệt kê card khá tốn, còn đọc bộ đếm của từng card thì rẻ
            _adaptersTick = tick;
        }

        long down = 0, up = 0;
        var current = new Dictionary<string, (long Down, long Up)>();
        try
        {
            foreach (var adapter in _adapters)
            {
                var statistics = adapter.GetIPStatistics();
                var now = current[adapter.Id] = (statistics.BytesReceived, statistics.BytesSent);
                if (!_bytes.TryGetValue(adapter.Id, out var before)) continue;
                down += Math.Max(0, now.Down - before.Down); // bộ đếm có thể về 0 khi card khởi động lại
                up += Math.Max(0, now.Up - before.Up);
            }
        }
        catch (NetworkInformationException)
        {
            _adapters = []; // card vừa bị rút: lần sau liệt kê lại
            _bytes.Clear();
            return default;
        }

        _bytes.Clear();
        foreach (var (id, value) in current) _bytes[id] = value;
        var seconds = (tick - _networkTick) / 1000.0;
        _networkTick = tick;
        return (down, up, seconds);
    }

    private static List<NetworkInterface> FindAdapters()
    {
        var active = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                        n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .ToList();

        // Card ảo (Hyper-V, VPN) đếm trùng với card thật; card có gateway là card thật sự ra mạng.
        // Mạng nội bộ trên tàu có thể không có gateway, khi đó lấy tất cả.
        var routed = active.Where(n => n.GetIPProperties().GatewayAddresses.Count > 0).ToList();
        return routed.Count > 0 ? routed : active;
    }
}
