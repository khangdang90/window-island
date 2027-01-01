namespace DynamicIsland.Core.Tests;

public sealed class DataUsageTests : IDisposable
{
    private static readonly DateOnly Day = new(2027, 1, 1);
    private readonly string _dir = Directory.CreateTempSubdirectory("island-").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void Adds_up_within_a_day_and_keeps_days_apart()
    {
        var usage = new DataUsage();
        usage.Add(Day, 100, 10);
        usage.Add(Day, 50, 5);
        usage.Add(Day.AddDays(1), 7, 3);
        Assert.Equal((150, 15), (usage.On(Day).Down, usage.On(Day).Up));
        Assert.Equal((7, 3), (usage.On(Day.AddDays(1)).Down, usage.On(Day.AddDays(1)).Up));
        Assert.Equal(0, usage.On(Day.AddDays(2)).Down);
        Assert.Equal(2, usage.Days.Count);
    }

    [Fact]
    public void Newest_day_comes_first_even_when_the_clock_goes_back()
    {
        var usage = new DataUsage();
        foreach (var offset in new[] { 1, 3, 2, 0 }) usage.Add(Day.AddDays(offset), 1, 1);
        Assert.Equal([3, 2, 1, 0], usage.Days.Select(d => d.Day.DayNumber - Day.DayNumber));
    }

    [Fact]
    public void Nothing_is_stored_without_traffic_and_old_days_are_dropped()
    {
        var usage = new DataUsage();
        usage.Add(Day, 0, 0);
        Assert.Empty(usage.Days);
        for (var i = 0; i < DataUsage.MaxDays + 5; i++) usage.Add(Day.AddDays(i), 1, 1);
        Assert.Equal(DataUsage.MaxDays, usage.Days.Count);
        Assert.Equal(Day.AddDays(5), usage.Days[^1].Day);
    }

    [Fact]
    public void Survives_a_restart()
    {
        var store = new JsonStore<DataUsage>(Path.Combine(_dir, "usage.json"));
        var usage = new DataUsage();
        usage.Add(Day, 5_000_000_000, 7);
        store.Save(usage);
        var again = store.Load();
        again.Add(Day, 1, 1);
        Assert.Equal((5_000_000_001, 8), (Assert.Single(again.Days).Down, again.Days[0].Up));
    }
}
