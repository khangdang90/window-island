using Microsoft.Win32;
using Windows.ApplicationModel;

namespace DynamicIsland.App.Services;

/// <summary>
/// Khởi động cùng Windows. Bản thường dùng khóa Run của người dùng hiện tại (không cần quyền admin);
/// bản Store phải dùng StartupTask khai báo trong store/AppxManifest.xml.
/// </summary>
internal static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "DynamicIsland"; // installer/setup.iss xóa đúng tên này khi gỡ cài đặt

    public static bool IsEnabled
    {
        get
        {
            if (Packaged.IsStore) return OnTask(task => Task.FromResult(task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy));
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string;
        }
        set
        {
            if (Packaged.IsStore)
            {
                // Nếu người dùng đã tắt trong Task Manager thì Windows không cho app tự bật lại; công tắc sẽ quay về tắt.
                OnTask(async task => { if (value) await task.RequestEnableAsync(); else task.Disable(); return true; });
                return;
            }
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    // Chạy ở luồng khác để chờ kết quả mà không khóa luồng giao diện vào chính nó.
    private static bool OnTask(Func<StartupTask, Task<bool>> action) =>
        Task.Run(async () => await action(await StartupTask.GetAsync(ValueName))).GetAwaiter().GetResult();
}
