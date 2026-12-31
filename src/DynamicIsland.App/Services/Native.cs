using System.Runtime.InteropServices;
using DynamicIsland.Core;

// Bắt buộc khi truyền struct tự định nghĩa (PixelRect) thẳng vào hàm Win32.
[assembly: System.Runtime.CompilerServices.DisableRuntimeMarshalling]

namespace DynamicIsland.App.Services;

/// <summary>Các hàm Win32 mà .NET không có sẵn.</summary>
internal static unsafe partial class Native
{
    public const int WM_HOTKEY = 0x0312, WM_CLIPBOARDUPDATE = 0x031D;
    public const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
    public const long WS_CAPTION = 0x00C00000, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
    public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOACTIVATE = 0x10;
    public const uint MOD_NOREPEAT = 0x4000;
    public static readonly nint HWND_TOPMOST = -1;

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfoEx
    {
        public int Size;
        public PixelRect Monitor, Work;
        public uint Flags;
        public fixed char Device[32];
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryStatus
    {
        public uint Length, Load;
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PowerStatus
    {
        public byte AcLine, BatteryFlag, BatteryPercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [LibraryImport("user32", EntryPoint = "GetWindowLongPtrW")] public static partial long GetWindowLong(nint hwnd, int index);
    [LibraryImport("user32", EntryPoint = "SetWindowLongPtrW")] public static partial long SetWindowLong(nint hwnd, int index, long value);
    [LibraryImport("user32")] public static partial int SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [LibraryImport("user32")] public static partial int GetWindowRect(nint hwnd, out PixelRect rect);
    [LibraryImport("user32")] public static partial nint GetForegroundWindow();
    [LibraryImport("user32")] public static partial uint GetMessagePos();

    /// <summary>Vị trí ngang của chuột trên màn hình (pixel) lúc xảy ra sự kiện đang xử lý; màn hình bên trái có số âm.</summary>
    public static int MessageCursorX() => (short)(GetMessagePos() & 0xFFFF);
    [LibraryImport("user32")] public static partial int SetForegroundWindow(nint hwnd);
    [LibraryImport("user32")] public static partial int IsZoomed(nint hwnd);
    [LibraryImport("user32")] public static partial uint GetWindowThreadProcessId(nint hwnd, out uint processId);
    [LibraryImport("user32")] private static partial int GetClassNameW(nint hwnd, char* name, int max);
    [LibraryImport("user32", SetLastError = true)] public static partial int RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [LibraryImport("user32")] public static partial int UnregisterHotKey(nint hwnd, int id);
    [LibraryImport("user32")] public static partial int AddClipboardFormatListener(nint hwnd);
    [LibraryImport("user32")] public static partial int RemoveClipboardFormatListener(nint hwnd);
    [LibraryImport("user32")] private static partial int EnumDisplayMonitors(nint hdc, nint clip, delegate* unmanaged<nint, nint, nint, nint, int> callback, nint data);
    [LibraryImport("user32")] private static partial int GetMonitorInfoW(nint monitor, ref MonitorInfoEx info);
    [LibraryImport("shcore")] private static partial int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);
    [LibraryImport("kernel32")] public static partial int GetSystemTimes(out long idle, out long kernel, out long user);
    [LibraryImport("kernel32")] public static partial int GlobalMemoryStatusEx(ref MemoryStatus status);
    [LibraryImport("kernel32")] public static partial int GetSystemPowerStatus(out PowerStatus status);

    public static string ClassName(nint hwnd)
    {
        var buffer = stackalloc char[256];
        return new string(buffer, 0, GetClassNameW(hwnd, buffer, 256));
    }

    public sealed record Screen(string Device, PixelRect Bounds, PixelRect Work, bool IsPrimary, double Scale);

    /// <summary>Các màn hình đang nối, màn hình chính đứng đầu.</summary>
    public static List<Screen> Screens()
    {
        var handles = new List<nint>();
        var pin = GCHandle.Alloc(handles);
        try { EnumDisplayMonitors(0, 0, &Collect, GCHandle.ToIntPtr(pin)); }
        finally { pin.Free(); }

        var screens = new List<Screen>();
        foreach (var handle in handles)
        {
            var info = new MonitorInfoEx { Size = sizeof(MonitorInfoEx) };
            if (GetMonitorInfoW(handle, ref info) == 0) continue;
            var scale = GetDpiForMonitor(handle, 0, out var dpi, out _) == 0 ? dpi / 96.0 : 1;
            screens.Add(new Screen(new string(info.Device), info.Monitor, info.Work, (info.Flags & 1) != 0, scale));
        }
        return [.. screens.OrderByDescending(s => s.IsPrimary).ThenBy(s => s.Device, StringComparer.Ordinal)];
    }

    [UnmanagedCallersOnly]
    private static int Collect(nint monitor, nint hdc, nint rect, nint data)
    {
        ((List<nint>)GCHandle.FromIntPtr(data).Target!).Add(monitor);
        return 1;
    }
}
