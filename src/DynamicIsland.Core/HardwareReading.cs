namespace DynamicIsland.Core;

/// <summary>Rút gọn các bộ đếm phần cứng của Windows thành một con số để hiện.</summary>
public static class HardwareReading
{
    /// <summary>
    /// Mỗi bộ đếm là một tiến trình trên một bộ phận của GPU (3D, giải mã video...).
    /// Cộng theo từng bộ phận rồi lấy bộ phận bận nhất, giống Task Manager.
    /// </summary>
    public static double? Gpu(IEnumerable<(string Name, double Value)> engines)
    {
        // Tên dạng "pid_123_luid_0x0_0x1_phys_0_eng_0_engtype_3D". NPU cũng nằm trong danh sách này nhưng không phải GPU.
        var totals = engines
            .Where(e => e.Name.Contains("_luid_") && !e.Name.EndsWith("engtype_neural", StringComparison.OrdinalIgnoreCase))
            .GroupBy(e => e.Name[e.Name.IndexOf("_luid_", StringComparison.Ordinal)..])
            .Select(g => g.Sum(e => e.Value)).ToList();
        return totals.Count == 0 ? null : Math.Clamp(totals.Max(), 0, 100);
    }

    /// <summary>
    /// Windows không cho app thường đọc cảm biến nằm trong chip, chỉ có các vùng nhiệt trong thân máy và không ghi vùng nào là bộ xử lý.
    /// Vì vậy lấy vùng nóng nhất làm số ước lượng cho bộ xử lý, trung bình các vùng làm nhiệt độ máy.
    /// Chỉ có một vùng thì không đoán đó là bộ xử lý.
    /// </summary>
    /// <param name="tenthsOfKelvin">Đơn vị gốc của Windows: phần mười độ Kelvin. Vùng không hoạt động báo 0 nên bị loại.</param>
    public static (double? Processor, double? Machine) Temperatures(IEnumerable<double> tenthsOfKelvin)
    {
        var celsius = tenthsOfKelvin.Select(t => t / 10 - 273.15).Where(c => c is > 0 and < 130).ToList();
        return (celsius.Count < 2 ? null : celsius.Max(), celsius.Count == 0 ? null : celsius.Average());
    }
}
