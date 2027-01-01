namespace DynamicIsland.Core.Tests;

public class LunarCalendarTests
{
    /// <summary>Mùng 1 Tết. Các năm 1968, 1985, 2007, 2030 lịch Việt Nam khác lịch Trung Quốc.</summary>
    [Theory]
    [InlineData(1968, 1, 29)]
    [InlineData(1985, 1, 21)]
    [InlineData(2000, 2, 5)]
    [InlineData(2007, 2, 17)]
    [InlineData(2023, 1, 22)]
    [InlineData(2024, 2, 10)]
    [InlineData(2025, 1, 29)]
    [InlineData(2026, 2, 17)]
    [InlineData(2027, 2, 6)]
    [InlineData(2030, 2, 2)]
    public void Tet_falls_on_the_known_day(int year, int month, int day) =>
        Assert.Equal(new LunarDate(1, 1, year, false), LunarCalendar.From(new DateOnly(year, month, day)));

    [Theory]
    [InlineData(2023, 3, 22, 2)]
    [InlineData(2025, 7, 25, 6)]
    public void Leap_month_starts_on_the_known_day(int year, int month, int day, int lunarMonth) =>
        Assert.Equal(new LunarDate(1, lunarMonth, year, true), LunarCalendar.From(new DateOnly(year, month, day)));

    /// <summary>Từng ngày phải nối tiếp nhau: hoặc tăng 1, hoặc sang mùng 1 sau ngày 29/30.</summary>
    [Fact]
    public void Days_run_on_without_gaps()
    {
        var previous = LunarCalendar.From(new DateOnly(1900, 12, 31));
        for (var date = new DateOnly(1901, 1, 1); date.Year <= 2100; date = date.AddDays(1))
        {
            var lunar = LunarCalendar.From(date);
            if (lunar.Day != 1) Assert.Equal(previous with { Day = previous.Day + 1 }, lunar);
            else
            {
                Assert.InRange(previous.Day, 29, 30);
                var next = previous.Month == 12 ? (1, previous.Year + 1) : (previous.Month + 1, previous.Year);
                Assert.Equal(lunar.IsLeap ? (previous.Month, previous.Year) : next, (lunar.Month, lunar.Year));
            }
            previous = lunar;
        }
    }
}
