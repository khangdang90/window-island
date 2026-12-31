using DynamicIsland.Core;

namespace DynamicIsland.App.Services;

/// <summary>Cho biết màn hình của island có đang bị game, phim hoặc trình chiếu chiếm trọn không.</summary>
internal static class FullscreenDetector
{
    public static bool IsCovered(PixelRect monitor)
    {
        var hwnd = Native.GetForegroundWindow();
        if (hwnd == 0) return false;

        Native.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == Environment.ProcessId) return false;

        // Desktop và các lớp phủ của Windows (Alt+Tab, Start) cũng phủ kín màn hình nhưng không phải app toàn màn hình.
        if (Native.ClassName(hwnd) is "Progman" or "WorkerW" or "XamlExplorerHostIslandWindow" or "Windows.UI.Core.CoreWindow")
            return false;

        if (Native.GetWindowRect(hwnd, out var rect) == 0) return false;
        var hasCaption = (Native.GetWindowLong(hwnd, Native.GWL_STYLE) & Native.WS_CAPTION) == Native.WS_CAPTION;
        return ScreenLayout.IsFullscreen(rect, monitor, hasCaption && Native.IsZoomed(hwnd) != 0);
    }
}
