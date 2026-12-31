using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public sealed class JsonStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("island-").FullName;
    private string FilePath => Path.Combine(_dir, "sub", "notes.json");
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void Missing_file_gives_default() => Assert.Empty(new JsonStore<NoteBook>(FilePath).Load().Notes);

    [Fact]
    public void Round_trips_and_leaves_no_temp_file()
    {
        var store = new JsonStore<NoteBook>(FilePath);
        var book = new NoteBook();
        book.Add(DateTime.UtcNow).Text = "Kiểm tra hầm hàng số 3";
        store.Save(book);
        store.Save(book);
        Assert.Equal("Kiểm tra hầm hàng số 3", Assert.Single(store.Load().Notes).Text);
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!));
    }

    [Theory]
    [InlineData("{ hỏng")]
    [InlineData("")]
    [InlineData("null")]
    public void Corrupt_file_is_kept_as_backup(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);
        Assert.Empty(new JsonStore<NoteBook>(FilePath).Load().Notes);
        var backup = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!));
        Assert.EndsWith(".bak", backup);
        Assert.Equal(content, File.ReadAllText(backup));
    }

    [Fact]
    public void Utc_kind_survives_saving()
    {
        var store = new JsonStore<AlarmBook>(FilePath);
        var book = new AlarmBook();
        var due = new DateTime(2027, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        book.AddReminder(due, "x");
        store.Save(book);
        var loaded = store.Load().Alarms[0].DueUtc;
        Assert.Equal(due, loaded);
        Assert.Equal(DateTimeKind.Utc, loaded.Kind);
    }
}

public class NoteTests
{
    [Fact]
    public void Search_ignores_case_and_vietnamese_marks()
    {
        var book = new NoteBook();
        book.Add(DateTime.UtcNow).Text = "Đại phó kiểm tra Dằn tàu";
        book.Add(DateTime.UtcNow).Text = "Khác";
        Assert.Single(book.Search("dai pho"));
        Assert.Single(book.Search(" DẰN "));
        Assert.Equal(2, book.Search("  ").Count());
    }

    [Fact]
    public void Deleted_note_returns_to_its_place()
    {
        var book = new NoteBook();
        book.Add(DateTime.UtcNow); var middle = book.Add(DateTime.UtcNow); book.Add(DateTime.UtcNow);
        var index = book.Delete(middle);
        Assert.DoesNotContain(middle, book.Notes);
        book.Restore(middle, index);
        Assert.Same(middle, book.Notes[1]);
        Assert.Equal(-1, book.Delete(new Note()));
    }
}

public class AlarmTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Alarm_stays_due_until_removed_or_snoozed()
    {
        var book = new AlarmBook();
        var timer = book.AddTimer(TimeSpan.FromMinutes(10), " trà ", Now);
        Assert.Equal("trà", timer.Text);
        Assert.Empty(book.Due(Now.AddMinutes(9)));
        Assert.Same(timer, Assert.Single(book.Due(Now.AddDays(3))));

        book.Snooze(timer, Now.AddDays(3));
        Assert.Empty(book.Due(Now.AddDays(3)));
        Assert.Single(book.Due(Now.AddDays(3).AddMinutes(5)));

        book.Remove(timer);
        Assert.Empty(book.Alarms);
    }

    [Fact]
    public void Lists_are_sorted_by_time()
    {
        var book = new AlarmBook();
        book.AddReminder(Now.AddHours(2), "b");
        book.AddReminder(Now.AddHours(1), "a");
        Assert.Equal(["a", "b"], book.Upcoming(Now).Select(a => a.Text));
        Assert.Equal(["a", "b"], book.Due(Now.AddHours(2)).Select(a => a.Text));
    }

    [Theory]
    [InlineData("14:30", 870)] [InlineData("9:05", 545)] [InlineData(" 0905 ", 545)] [InlineData("0000", 0)]
    public void Parses_clock(string text, int minutes)
    {
        Assert.True(TimeText.TryParseClock(text, out var time));
        Assert.Equal(minutes, time.TotalMinutes);
    }

    [Theory]
    [InlineData("24:00")] [InlineData("12:60")] [InlineData("930")] [InlineData("")] [InlineData(null)] [InlineData("abc")]
    public void Rejects_bad_clock(string? text) => Assert.False(TimeText.TryParseClock(text, out _));

    [Theory]
    [InlineData("25", 25)] [InlineData("1:30", 90)] [InlineData("1440", 1440)] [InlineData("24:00", 1440)]
    public void Parses_duration(string text, int minutes)
    {
        Assert.True(TimeText.TryParseDuration(text, out var duration));
        Assert.Equal(minutes, duration.TotalMinutes);
    }

    [Theory]
    [InlineData("0")] [InlineData("-5")] [InlineData("1441")] [InlineData("1:60")] [InlineData("1:2:3")]
    [InlineData("99999999999")] [InlineData(":")] [InlineData(null)]
    public void Rejects_bad_duration(string? text) => Assert.False(TimeText.TryParseDuration(text, out _));

    [Theory]
    [InlineData(300, "05:00")] [InlineData(299.2, "05:00")] [InlineData(0.1, "00:01")] [InlineData(0, "00:00")]
    [InlineData(-9, "00:00")] [InlineData(3661, "1:01:01")]
    public void Formats_countdown(double seconds, string expected) =>
        Assert.Equal(expected, TimeText.Countdown(TimeSpan.FromSeconds(seconds)));
}

public class ClockTests
{
    [Theory]
    [InlineData(0, "UTC")] [InlineData(420, "UTC+7")] [InlineData(345, "UTC+5:45")] [InlineData(-210, "UTC−3:30")]
    public void Formats_offset(int minutes, string expected) => Assert.Equal(expected, ShipClock.OffsetText(minutes));

    [Fact]
    public void Ship_time_crosses_midnight_and_clamps()
    {
        var utc = new DateTime(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTime(2027, 1, 1, 3, 0, 0), ShipClock.At(utc, 420));
        Assert.Equal(ShipClock.At(utc, 840), ShipClock.At(utc, 9999));
        Assert.Equal(-720, ShipClock.Clamp(-721));
    }

    [Theory]
    [InlineData(2026, 12)] [InlineData(2027, 2)] [InlineData(2028, 2)]
    public void Month_grid_starts_monday_and_covers_month(int year, int month)
    {
        var days = MonthGrid.Days(year, month);
        Assert.Equal(42, days.Count);
        Assert.Equal(DayOfWeek.Monday, days[0].DayOfWeek);
        Assert.Contains(new DateOnly(year, month, 1), days);
        Assert.Contains(new DateOnly(year, month, DateTime.DaysInMonth(year, month)), days);
    }
}

public class ShelfTests
{
    [Fact]
    public void Clipboard_deduplicates_and_caps()
    {
        var history = new ClipboardHistory();
        for (var i = 0; i < 25; i++) history.Add($"mục {i}");
        Assert.Equal(ClipboardHistory.Capacity, history.Items.Count);
        Assert.Equal("mục 24", history.Items[0]);
        Assert.False(history.Add("mục 24"));
        Assert.True(history.Add("mục 10"));
        Assert.Equal("mục 10", history.Items[0]);
        Assert.Equal(ClipboardHistory.Capacity, history.Items.Count);
        Assert.False(history.Add("  \n"));
        Assert.False(history.Add(new string('x', ClipboardHistory.MaxLength + 1)));
    }

    [Fact]
    public void Tray_ignores_duplicate_paths()
    {
        var tray = new FileTray();
        tray.Add([@"C:\a.pdf", @"c:\A.PDF", @"C:\b.pdf"]);
        Assert.Equal(2, tray.Paths.Count);
    }
}

public class IslandStateTests
{
    [Fact]
    public void Follows_priority_order()
    {
        var state = new IslandState();
        var changes = 0;
        state.Changed += () => changes++;

        state.SetHover(true); Assert.Equal(IslandMode.Peek, state.Mode);
        state.SetHover(true); Assert.Equal(1, changes);
        state.SetAlert(true); Assert.Equal(IslandMode.Alert, state.Mode);
        state.Expand(); Assert.Equal(IslandMode.Expanded, state.Mode);
        state.SetHover(false); Assert.Equal(IslandMode.Expanded, state.Mode);
        state.Collapse(); Assert.Equal(IslandMode.Alert, state.Mode);
        state.SetAlert(false); Assert.Equal(IslandMode.Collapsed, state.Mode);
    }

    [Fact]
    public void Collapse_wins_over_hover()
    {
        var state = new IslandState();
        state.SetHover(true); state.Expand(); state.Collapse();
        Assert.Equal(IslandMode.Collapsed, state.Mode);
    }
}

public class ScreenTests
{
    private static readonly PixelRect Monitor = new(1920, 0, 3840, 1080);

    [Fact]
    public void Centers_on_monitor_with_scale()
    {
        var rect = ScreenLayout.Place(Monitor, 1.5, 640, 440, 0);
        Assert.Equal(new PixelRect(2400, 0, 3360, 660), rect);
    }

    [Fact]
    public void Offset_never_leaves_monitor()
    {
        Assert.Equal(3840, ScreenLayout.Place(Monitor, 1, 640, 440, 99999).Right);
        Assert.Equal(1920, ScreenLayout.Place(Monitor, 1, 640, 440, -99999).Left);
    }

    [Theory]
    [InlineData(1, 156)]
    [InlineData(1.25, 354)]
    [InlineData(1.5, 600)]
    public void Pill_reaches_both_edges_but_stays_on_screen(double scale, double pill)
    {
        var offset = ScreenLayout.MaxOffset(Monitor, scale, 156);
        foreach (var side in new[] { -1, 1 })
        {
            var window = ScreenLayout.Place(Monitor, scale, 640, 440, side * offset);
            var shift = ScreenLayout.PillShift(Monitor, scale, 640, pill, side * offset);
            var center = (window.Left + window.Right) / 2.0 + shift * scale;
            var gap = side > 0 ? Monitor.Right - center - pill * scale / 2 : center - pill * scale / 2 - Monitor.Left;
            Assert.InRange(gap, 6 * scale - 1, 6 * scale + 1);
        }
    }

    [Fact]
    public void Pill_stays_centered_in_window_until_window_hits_edge()
    {
        Assert.Equal(0, ScreenLayout.PillShift(Monitor, 1, 640, 156, 640));
        Assert.Equal(40, ScreenLayout.PillShift(Monitor, 1, 640, 156, 680));
    }

    [Fact]
    public void Detects_fullscreen()
    {
        Assert.True(ScreenLayout.IsFullscreen(Monitor, Monitor, false));
        Assert.False(ScreenLayout.IsFullscreen(new(1912, -8, 3848, 1088), Monitor, true));
        Assert.False(ScreenLayout.IsFullscreen(new(1920, 0, 3840, 1032), Monitor, false));
        Assert.False(ScreenLayout.IsFullscreen(new(0, 0, 1920, 1080), Monitor, false));
    }
}
