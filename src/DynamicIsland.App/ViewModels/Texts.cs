using System.Globalization;

namespace DynamicIsland.App.ViewModels;

internal static class Texts
{
    /// <summary>Ngày viết gọn kiểu tiếng Anh: "Thu 31 Dec".</summary>
    public static string ShortDay(DateTime day) => day.ToString("ddd d MMM", CultureInfo.InvariantCulture);

    /// <summary>"14:30" nếu trong hôm nay, ngược lại "Thu 31 Dec 14:30".</summary>
    public static string When(DateTime local, DateTime nowLocal) =>
        local.Date == nowLocal.Date ? $"{local:HH:mm}" : $"{ShortDay(local)} {local:HH:mm}";

    public static string Speed(double bytesPerSecond) => bytesPerSecond switch
    {
        >= 1024 * 1024 => string.Create(Lang.Numbers, $"{bytesPerSecond / 1024 / 1024:0.0} MB/s"),
        _ => string.Create(Lang.Numbers, $"{bytesPerSecond / 1024:0} KB/s"),
    };

    public static string Size(long bytes) => bytes switch
    {
        >= 1024 * 1024 * 1024 => string.Create(Lang.Numbers, $"{bytes / 1024.0 / 1024 / 1024:0.00} GB"),
        >= 1024 * 1024 => string.Create(Lang.Numbers, $"{bytes / 1024.0 / 1024:0} MB"),
        _ => string.Create(Lang.Numbers, $"{bytes / 1024.0:0} KB"),
    };

    public static string Track(TimeSpan time) =>
        time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{(int)time.TotalMinutes}:{time:ss}";
}
