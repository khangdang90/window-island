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

    /// <summary>
    /// Cửa sổ phóng to (maximized) có thanh tiêu đề không tính là toàn màn hình, dù khi taskbar tự ẩn
    /// nó cũng phủ kín màn hình.
    /// </summary>
    public static bool IsFullscreen(PixelRect window, PixelRect monitor, bool maximizedWithCaption) =>
        !maximizedWithCaption && window.Covers(monitor);
}
