using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace DynamicIsland.App.Services;

/// <summary>Theo dõi văn bản được copy. Bỏ qua nội dung mà app nguồn (vd. trình quản lý mật khẩu) yêu cầu không lưu.</summary>
internal sealed class ClipboardService(nint hwnd, Action<string> onText) : IDisposable
{
    private bool _listening;

    public void SetEnabled(bool enabled)
    {
        if (enabled == _listening) return;
        _listening = enabled;
        if (enabled) Native.AddClipboardFormatListener(hwnd);
        else Native.RemoveClipboardFormatListener(hwnd);
    }

    public async void OnClipboardChanged()
    {
        // App khác có thể đang giữ clipboard, thử lại vài lần rồi thôi.
        for (var attempt = 0; attempt < 4 && _listening; attempt++)
        {
            try
            {
                var data = Clipboard.GetDataObject();
                if (data is null || IsPrivate(data)) return;
                if (data.GetDataPresent(DataFormats.UnicodeText) && data.GetData(DataFormats.UnicodeText) is string text)
                    onText(text);
                return;
            }
            catch (Exception e) when (e is ExternalException or OutOfMemoryException)
            {
                await Task.Delay(60);
            }
        }
    }

    private static bool IsPrivate(IDataObject data)
    {
        if (data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") ||
            data.GetDataPresent("Clipboard Viewer Ignore")) return true;

        // DWORD 0 nghĩa là "không đưa vào lịch sử". Không đọc được thì coi như riêng tư cho an toàn.
        const string history = "CanIncludeInClipboardHistory";
        if (!data.GetDataPresent(history)) return false;
        return data.GetData(history) is not MemoryStream { Length: >= 4 } stream || BitConverter.ToInt32(stream.ToArray()) == 0;
    }

    /// <returns>false nếu clipboard đang bị app khác giữ.</returns>
    public static bool TryCopy(string text)
    {
        try { Clipboard.SetDataObject(text, copy: true); return true; }
        catch (ExternalException) { return false; }
    }

    public void Dispose() => SetEnabled(false);
}
