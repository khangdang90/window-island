namespace DynamicIsland.Core;

public sealed class AppSettings
{
    /// <summary>Tên thiết bị màn hình (vd. \\.\DISPLAY2); null là màn hình chính.</summary>
    public string? Monitor { get; set; }
    public int HorizontalOffset { get; set; }
    public bool ClipboardEnabled { get; set; } = true;
    /// <summary>Luôn hiện tốc độ mạng trên viên thuốc.</summary>
    public bool ShowNetwork { get; set; } = true;
    /// <summary>Hiện bài đang phát trên viên thuốc và phần xem nhanh. Tab Nhạc không bị ảnh hưởng.</summary>
    public bool ShowMusic { get; set; } = true;
    /// <summary>"vi" hoặc "en".</summary>
    public string Language { get; set; } = "vi";
    /// <summary>Thư mục tìm bản cập nhật khi không có mạng (USB, Google Drive đã đồng bộ...). Trống là chưa chọn.</summary>
    public string UpdateFolder { get; set; } = "";
    public int ShipOffsetMinutes { get; set; }
    public string LastTab { get; set; } = "";

    /// <summary>Tổ hợp phím theo mã của Windows: Modifiers là MOD_*, Key là mã phím ảo (virtual key).</summary>
    public uint HotkeyModifiers { get; set; } = 0x0003; // Ctrl + Alt
    public uint HotkeyKey { get; set; } = 0x20;         // Space
}
