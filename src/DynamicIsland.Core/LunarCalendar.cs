namespace DynamicIsland.Core;

public readonly record struct LunarDate(int Day, int Month, int Year, bool IsLeap);

/// <summary>
/// Âm lịch Việt Nam, tính theo thuật toán của Hồ Ngọc Đức: điểm sóc (new moon) và trung khí lấy theo GMT+7.
/// Không dùng ChineseLunisolarCalendar của .NET vì lịch đó theo GMT+8, có năm lệch ngày Tết.
/// </summary>
public static class LunarCalendar
{
    private const double Zone = 7 / 24.0;
    private const double Rad = Math.PI / 180;
    private const double MonthLength = 29.530588853;
    private const int JulianOffset = 1721426; // số ngày Julius = DateOnly.DayNumber + số này

    public static LunarDate From(DateOnly date)
    {
        var day = date.DayNumber + JulianOffset;
        var k = (int)Math.Floor((day - 2415021.076998695) / MonthLength) + 1;
        var start = NewMoon(k);
        while (start > day) start = NewMoon(--k); // có tháng phải lùi hai lần, vd. ngày 7/5/2054

        // Tháng 11 âm luôn chứa ngày Đông chí; đếm tháng từ tháng 11 đứng trước ngày cần tính.
        var year = date.Year;
        var from = Month11(year);
        if (from > start) from = Month11(--year);
        var to = Month11(year + 1);

        var index = (int)Math.Round((start - from) / MonthLength);
        var leap = to - from > 365 ? LeapIndex(from) : int.MaxValue;
        var month = 11 + index - (index >= leap ? 1 : 0);
        return new(day - start + 1, month > 12 ? month - 12 : month, month > 12 ? year + 1 : year, index == leap);
    }

    /// <summary>Ngày đầu của tháng 11 âm trong năm dương lịch này.</summary>
    private static int Month11(int year)
    {
        var lastDay = new DateOnly(year, 12, 31).DayNumber + JulianOffset;
        var k = (int)Math.Floor((lastDay - 2415021) / MonthLength);
        var start = NewMoon(k);
        return SunSector(start) >= 9 ? NewMoon(k - 1) : start;
    }

    /// <summary>Tháng nhuận là tháng đầu tiên sau tháng 11 không chứa trung khí.</summary>
    private static int LeapIndex(int month11)
    {
        var k = (int)Math.Floor((month11 - 2415021.076998695) / MonthLength + 0.5);
        var i = 1;
        while (SunSector(NewMoon(k + i)) != SunSector(NewMoon(k + i + 1))) i++;
        return i;
    }

    /// <summary>Ngày Julius (theo GMT+7) chứa điểm sóc thứ k tính từ 1/1/1900.</summary>
    private static int NewMoon(int k)
    {
        var t = k / 1236.85;
        var t2 = t * t;
        var t3 = t2 * t;
        var mean = 2415020.75933 + 29.53058868 * k + 0.0001178 * t2 - 0.000000155 * t3
            + 0.00033 * Math.Sin((166.56 + 132.87 * t - 0.009173 * t2) * Rad);
        var sun = (359.2242 + 29.10535608 * k - 0.0000333 * t2 - 0.00000347 * t3) * Rad;
        var moon = (306.0253 + 385.81691806 * k + 0.0107306 * t2 + 0.00001236 * t3) * Rad;
        var node = (21.2964 + 390.67050646 * k - 0.0016528 * t2 - 0.00000239 * t3) * Rad;
        var correction = (0.1734 - 0.000393 * t) * Math.Sin(sun) + 0.0021 * Math.Sin(2 * sun)
            - 0.4068 * Math.Sin(moon) + 0.0161 * Math.Sin(2 * moon) - 0.0004 * Math.Sin(3 * moon)
            + 0.0104 * Math.Sin(2 * node) - 0.0051 * Math.Sin(sun + moon) - 0.0074 * Math.Sin(sun - moon)
            + 0.0004 * Math.Sin(2 * node + sun) - 0.0004 * Math.Sin(2 * node - sun)
            - 0.0006 * Math.Sin(2 * node + moon) + 0.0010 * Math.Sin(2 * node - moon) + 0.0005 * Math.Sin(2 * moon + sun);
        var deltaT = t < -11
            ? 0.001 + 0.000839 * t + 0.0002261 * t2 - 0.00000845 * t3 - 0.000000081 * t * t3
            : -0.000278 + 0.000265 * t + 0.000262 * t2;
        return (int)Math.Floor(mean + correction - deltaT + 0.5 + Zone);
    }

    /// <summary>Cung 30° (0–11) của kinh độ Mặt Trời lúc bắt đầu ngày theo GMT+7; cung 9 bắt đầu từ Đông chí.</summary>
    private static int SunSector(int day)
    {
        var t = (day - 2451545.5 - Zone) / 36525;
        var t2 = t * t;
        var anomaly = (357.52910 + 35999.05030 * t - 0.0001559 * t2 - 0.00000048 * t * t2) * Rad;
        var longitude = 280.46645 + 36000.76983 * t + 0.0003032 * t2
            + (1.914600 - 0.004817 * t - 0.000014 * t2) * Math.Sin(anomaly)
            + (0.019993 - 0.000101 * t) * Math.Sin(2 * anomaly) + 0.000290 * Math.Sin(3 * anomaly);
        return (int)Math.Floor((longitude % 360 + 360) % 360 / 30);
    }
}
