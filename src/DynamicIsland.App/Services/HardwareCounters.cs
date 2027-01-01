using System.Runtime.InteropServices;
using DynamicIsland.Core;

namespace DynamicIsland.App.Services;

/// <summary>Số nào máy không cung cấp thì là null.</summary>
public sealed record Hardware(double? GpuPercent, double? ProcessorCelsius, double? MachineCelsius);

/// <summary>
/// Đọc mức dùng GPU và nhiệt độ từ bộ đếm hiệu năng của Windows (PDH), không cần quyền admin.
/// Máy không có bộ đếm tương ứng (máy ảo, driver cũ) thì trả về null.
/// </summary>
internal sealed unsafe partial class HardwareCounters
{
    private const uint FormatDouble = 0x200, MoreData = 0x800007D2;

    private nint _query, _gpu, _heat;

    [StructLayout(LayoutKind.Sequential)]
    private struct Item
    {
        public char* Name;
        public uint Status;
        public double Value;
    }

    public Hardware Read()
    {
        if (_query == 0)
        {
            if (PdhOpenQueryW(0, 0, out _query) != 0) { _query = 0; return new(null, null, null); }
            if (PdhAddEnglishCounterW(_query, @"\GPU Engine(*)\Utilization Percentage", 0, out _gpu) != 0) _gpu = 0;
            if (PdhAddEnglishCounterW(_query, @"\Thermal Zone Information(*)\High Precision Temperature", 0, out _heat) != 0) _heat = 0;
            PdhCollectQueryData(_query); // GPU tính từ hai lần đọc liên tiếp, nên lần đầu phải đọc hai lần
            Thread.Sleep(300);
        }
        PdhCollectQueryData(_query);
        var (processor, machine) = HardwareReading.Temperatures(Values(_heat).Select(v => v.Value));
        return new(HardwareReading.Gpu(Values(_gpu)), processor, machine);
    }

    /// <summary>Đóng bộ đếm khi không còn ai xem, để lần mở sau không tính trung bình qua cả quãng nghỉ.</summary>
    public void Close()
    {
        if (_query != 0) PdhCloseQuery(_query);
        _query = _gpu = _heat = 0;
    }

    private static List<(string Name, double Value)> Values(nint counter)
    {
        var values = new List<(string, double)>();
        uint size = 0;
        if (counter == 0 || PdhGetFormattedCounterArrayW(counter, FormatDouble, ref size, out _, null) != MoreData) return values;
        fixed (byte* buffer = new byte[size])
        {
            var items = (Item*)buffer;
            if (PdhGetFormattedCounterArrayW(counter, FormatDouble, ref size, out var count, items) != 0) return values;
            for (var i = 0; i < count; i++)
                if (items[i].Status <= 1) values.Add((new string(items[i].Name), items[i].Value)); // 0 và 1 là số hợp lệ
        }
        return values;
    }

    [LibraryImport("pdh")] private static partial uint PdhOpenQueryW(nint source, nint userData, out nint query);
    [LibraryImport("pdh", StringMarshalling = StringMarshalling.Utf16)] private static partial uint PdhAddEnglishCounterW(nint query, string path, nint userData, out nint counter);
    [LibraryImport("pdh")] private static partial uint PdhCollectQueryData(nint query);
    [LibraryImport("pdh")] private static partial uint PdhGetFormattedCounterArrayW(nint counter, uint format, ref uint size, out uint count, Item* items);
    [LibraryImport("pdh")] private static partial uint PdhCloseQuery(nint query);
}
