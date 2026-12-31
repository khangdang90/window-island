using System.Text;
using System.Windows.Input;

namespace DynamicIsland.App.Services;

/// <summary>Đăng ký một phím tắt toàn hệ thống.</summary>
internal sealed class HotkeyService(nint hwnd) : IDisposable
{
    public const int Id = 1;

    /// <returns>false nếu tổ hợp phím đã bị app khác chiếm.</returns>
    public bool Register(uint modifiers, uint key)
    {
        Unregister();
        return Native.RegisterHotKey(hwnd, Id, modifiers | Native.MOD_NOREPEAT, key) != 0;
    }

    public void Unregister() => Native.UnregisterHotKey(hwnd, Id);
    public void Dispose() => Unregister();

    public static string Describe(uint modifiers, uint key)
    {
        var text = new StringBuilder();
        if ((modifiers & 2) != 0) text.Append("Ctrl + ");
        if ((modifiers & 1) != 0) text.Append("Alt + ");
        if ((modifiers & 4) != 0) text.Append("Shift + ");
        if ((modifiers & 8) != 0) text.Append("Win + ");
        var name = KeyInterop.KeyFromVirtualKey((int)key);
        return text.Append(name is >= Key.D0 and <= Key.D9 ? (name - Key.D0).ToString() : name.ToString()).ToString();
    }
}
