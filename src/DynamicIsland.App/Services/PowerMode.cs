using System.Runtime.InteropServices;

namespace DynamicIsland.App.Services;

/// <summary>
/// Power mode của Windows (Settings, System, Power and battery). Quạt do máy tự điều khiển, app chỉ đổi được mức này:
/// mức thấp thì máy mát và quạt ít chạy hơn. Không cần quyền admin.
/// </summary>
internal static partial class PowerMode
{
    public static readonly Guid Auto = Guid.Empty;
    public static readonly Guid Quiet = new("961cc777-2547-4f9d-8174-7d86181b8a7a");
    public static readonly Guid Strong = new("ded574b5-45a0-4f42-8737-46345c09c238");

    /// <summary>Mức đang chọn, null nếu máy không hỗ trợ.</summary>
    public static Guid? Read()
    {
        try { return PowerGetActualOverlayScheme(out var mode) == 0 ? mode : null; }
        catch (EntryPointNotFoundException) { return null; } // Windows cũ chưa có hàm này
    }

    public static void Set(Guid mode) => PowerSetActiveOverlayScheme(mode);

    [LibraryImport("powrprof")] private static partial uint PowerGetActualOverlayScheme(out Guid mode);
    [LibraryImport("powrprof")] private static partial uint PowerSetActiveOverlayScheme(Guid mode);
}
