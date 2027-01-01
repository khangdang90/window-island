using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

public sealed record DayCell(int Day, bool InMonth, bool IsToday, LunarDate Lunar)
{
    /// <summary>Mùng 1 ghi kèm tháng ("1/12") để biết đang ở tháng âm nào.</summary>
    public string LunarShort => Lunar.Day == 1 ? $"1/{Lunar.Month}" : $"{Lunar.Day}";
    public string LunarFull => $"{Lunar.Day}/{Lunar.Month}/{Lunar.Year}";
}

public sealed partial class ClockViewModel : ObservableObject
{
    private readonly AppData _data;
    private DateOnly _month, _today;

    [ObservableProperty] public partial string LocalShort { get; private set; } = "";
    [ObservableProperty] public partial string LocalTime { get; private set; } = "";
    [ObservableProperty] public partial string LocalDate { get; private set; } = "";
    [ObservableProperty] public partial string LocalZone { get; private set; } = "";
    [ObservableProperty] public partial string UtcShort { get; private set; } = "";
    [ObservableProperty] public partial string UtcTime { get; private set; } = "";
    [ObservableProperty] public partial string UtcDate { get; private set; } = "";
    [ObservableProperty] public partial string ShipShort { get; private set; } = "";
    [ObservableProperty] public partial string ShipTime { get; private set; } = "";
    [ObservableProperty] public partial string ShipDate { get; private set; } = "";
    [ObservableProperty] public partial string ShipOffset { get; private set; } = "";
    [ObservableProperty] public partial string MonthTitle { get; private set; } = "";
    [ObservableProperty] public partial IReadOnlyList<DayCell> Days { get; private set; } = [];

    public ClockViewModel(AppData data)
    {
        _data = data;
        Tick(DateTime.UtcNow);
    }

    public void Tick(DateTime utc)
    {
        var local = utc.ToLocalTime();
        var ship = ShipClock.At(utc, _data.Settings.ShipOffsetMinutes);
        (LocalShort, LocalTime, LocalDate) = Format(local);
        (UtcShort, UtcTime, UtcDate) = Format(utc);
        (ShipShort, ShipTime, ShipDate) = Format(ship);
        LocalZone = ShipClock.OffsetText((int)TimeZoneInfo.Local.GetUtcOffset(utc).TotalMinutes);
        ShipOffset = ShipClock.OffsetText(ShipClock.Clamp(_data.Settings.ShipOffsetMinutes));

        var today = DateOnly.FromDateTime(local);
        if (today == _today) return;
        _today = today;
        ShowMonth(today);
    }

    private static (string Short, string Time, string Date) Format(DateTime time) =>
        ($"{time:HH:mm}", $"{time:HH:mm:ss}", Texts.ShortDay(time));

    [RelayCommand] private void ShipLater() => MoveShip(ShipClock.StepMinutes);
    [RelayCommand] private void ShipEarlier() => MoveShip(-ShipClock.StepMinutes);

    private void MoveShip(int minutes)
    {
        _data.Settings.ShipOffsetMinutes = ShipClock.Clamp(_data.Settings.ShipOffsetMinutes + minutes);
        _data.SaveSettings();
        Tick(DateTime.UtcNow);
    }

    [RelayCommand] private void NextMonth() => ShowMonth(_month.AddMonths(1));
    [RelayCommand] private void PreviousMonth() => ShowMonth(_month.AddMonths(-1));
    [RelayCommand] private void ThisMonth() => ShowMonth(_today);

    private void ShowMonth(DateOnly day)
    {
        _month = new DateOnly(day.Year, day.Month, 1);
        MonthTitle = _month.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        Days = [.. MonthGrid.Days(_month.Year, _month.Month)
            .Select(d => new DayCell(d.Day, d.Month == _month.Month, d == _today, LunarCalendar.From(d)))];
    }
}
