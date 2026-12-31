namespace DynamicIsland.Core;

/// <summary>Hình chữ nhật theo pixel vật lý, giống RECT của Windows.</summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;

    public bool Covers(PixelRect other) =>
        Left <= other.Left && Top <= other.Top && Right >= other.Right && Bottom >= other.Bottom;
}

public static class ScreenLayout
{
    /// <summary>
    /// Vị trí cửa sổ island: giữa cạnh trên, cộng độ lệch. Độ lệch bị giới hạn để
    /// phần mở rộng luôn nằm trong màn hình.
    /// </summary>
    public static PixelRect Place(PixelRect area, double scale, double width, double height, double offset)
    {
        var w = (int)Math.Round(width * scale);
        var h = (int)Math.Round(height * scale);
        var room = Math.Max(0, (area.Width - w) / 2);
        var left = area.Left + (area.Width - w) / 2 + (int)Math.Clamp(Math.Round(offset * scale), -room, room);
        return new PixelRect(left, area.Top, left + w, area.Top + h);
    }

    /// <summary>Khe hở giữa viên thuốc và mép bên màn hình, bằng khe hở phía trên.</summary>
    private const double EdgeGap = 6;

    /// <summary>Độ lệch lớn nhất để viên thuốc rộng <paramref name="pillWidth"/> nằm sát mép màn hình.</summary>
    public static double MaxOffset(PixelRect area, double scale, double pillWidth) =>
        Math.Max(0, (area.Width / scale - pillWidth) / 2 - EdgeGap);

    /// <summary>
    /// Khi cửa sổ đã chạm mép mà độ lệch vẫn còn, viên thuốc trượt tiếp bên trong cửa sổ một đoạn này.
    /// Viên thuốc càng rộng thì trượt càng ít, nên mở ra vẫn nằm trong màn hình.
    /// </summary>
    public static double PillShift(PixelRect area, double scale, double windowWidth, double pillWidth, double offset)
    {
        var room = Math.Max(0, (area.Width / scale - windowWidth) / 2);
        var limit = Math.Max(0, (windowWidth - pillWidth) / 2 - EdgeGap);
        var shift = Math.Clamp(offset - Math.Clamp(offset, -room, room), -limit, limit);
        return Math.Round(shift * scale) / scale; // tròn pixel để chữ không bị nhòe
    }

    /// <summary>
    /// Cửa sổ phóng to (maximized) có thanh tiêu đề không tính là toàn màn hình, dù khi taskbar tự ẩn
    /// nó cũng phủ kín màn hình.
    /// </summary>
    public static bool IsFullscreen(PixelRect window, PixelRect monitor, bool maximizedWithCaption) =>
        !maximizedWithCaption && window.Covers(monitor);
}
