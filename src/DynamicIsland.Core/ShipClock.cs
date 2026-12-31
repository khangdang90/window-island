namespace DynamicIsland.Core;

/// <summary>Giờ tàu (Ship's Time): độ lệch so với UTC do người dùng tự chỉnh.</summary>
public static class ShipClock
{
    public const int StepMinutes = 15;
    public const int MinOffset = -12 * 60;
    public const int MaxOffset = 14 * 60;

    public static int Clamp(int offsetMinutes) => Math.Clamp(offsetMinutes, MinOffset, MaxOffset);

    public static DateTime At(DateTime utc, int offsetMinutes) =>
        DateTime.SpecifyKind(utc.AddMinutes(Clamp(offsetMinutes)), DateTimeKind.Unspecified);

    public static string OffsetText(int offsetMinutes)
    {
        if (offsetMinutes == 0) return "UTC";
        var abs = Math.Abs(offsetMinutes);
        var text = $"UTC{(offsetMinutes < 0 ? '−' : '+')}{abs / 60}";
        return abs % 60 == 0 ? text : $"{text}:{abs % 60:00}";
    }
}

public static class MonthGrid
{
    /// <summary>42 ngày (6 tuần, bắt đầu từ Thứ Hai) phủ kín tháng được chọn.</summary>
    public static IReadOnlyList<DateOnly> Days(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var start = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        return [.. Enumerable.Range(0, 42).Select(start.AddDays)];
    }
}
