using System.Globalization;

namespace DynamicIsland.Core;

public enum AlarmKind { Timer, Reminder }

/// <summary>Một lần đếm ngược hoặc một việc nhắc. Cả hai chỉ khác nhau ở cách đặt giờ.</summary>
public sealed class Alarm
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public AlarmKind Kind { get; set; }
    public string Text { get; set; } = "";

    /// <summary>Lưu theo UTC nên tàu đổi múi giờ thì mốc nhắc vẫn đúng thời điểm.</summary>
    public DateTime DueUtc { get; set; }
}

public sealed class AlarmBook
{
    public static readonly TimeSpan SnoozeTime = TimeSpan.FromMinutes(5);

    public List<Alarm> Alarms { get; set; } = [];

    public Alarm AddTimer(TimeSpan duration, string text, DateTime nowUtc) =>
        Add(AlarmKind.Timer, text, nowUtc + duration);

    public Alarm AddReminder(DateTime dueUtc, string text) => Add(AlarmKind.Reminder, text, dueUtc);

    private Alarm Add(AlarmKind kind, string text, DateTime dueUtc)
    {
        var alarm = new Alarm { Kind = kind, Text = text.Trim(), DueUtc = dueUtc };
        Alarms.Add(alarm);
        return alarm;
    }

    /// <summary>
    /// Các mục đã đến giờ, cũ nhất trước. Mục chỉ biến mất khi người dùng bấm Xong,
    /// nên việc bị lỡ lúc tắt máy tự xuất hiện ở lần mở sau.
    /// </summary>
    public IReadOnlyList<Alarm> Due(DateTime nowUtc) =>
        [.. Alarms.Where(a => a.DueUtc <= nowUtc).OrderBy(a => a.DueUtc)];

    public IReadOnlyList<Alarm> Upcoming(DateTime nowUtc) =>
        [.. Alarms.Where(a => a.DueUtc > nowUtc).OrderBy(a => a.DueUtc)];

    public void Remove(Alarm alarm) => Alarms.Remove(alarm);

    public void Snooze(Alarm alarm, DateTime nowUtc) => alarm.DueUtc = nowUtc + SnoozeTime;
}

public static class TimeText
{
    /// <summary>Nhận "14:30", "9:05", "1430" hoặc "0905".</summary>
    public static bool TryParseClock(string? text, out TimeSpan time)
    {
        time = default;
        if (!DateTime.TryParseExact(text?.Trim(), ["H:mm", "HHmm"], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed)) return false;
        time = parsed.TimeOfDay;
        return true;
    }

    /// <summary>Nhận số phút "25", hoặc giờ:phút "1:30". Giới hạn trên 0 đến 24 giờ.</summary>
    public static bool TryParseDuration(string? text, out TimeSpan duration)
    {
        duration = default;
        var parts = (text ?? "").Trim().Split(':');
        if (parts.Length > 2) return false;

        var numbers = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]) || numbers[i] > 1440)
                return false;
        if (parts.Length == 2 && numbers[1] > 59) return false;

        var minutes = parts.Length == 2 ? numbers[0] * 60 + numbers[1] : numbers[0];
        if (minutes is < 1 or > 1440) return false;
        duration = TimeSpan.FromMinutes(minutes);
        return true;
    }

    /// <summary>Làm tròn lên giây để đếm ngược 5 phút bắt đầu ở 05:00 và chỉ về 00:00 khi đã hết giờ.</summary>
    public static string Countdown(TimeSpan left)
    {
        var seconds = Math.Max(0, (long)Math.Ceiling(left.TotalSeconds));
        return seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
