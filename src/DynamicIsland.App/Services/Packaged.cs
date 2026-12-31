using System.IO;
using System.Runtime.InteropServices;
using Windows.Storage;

namespace DynamicIsland.App.Services;

/// <summary>
/// Phân biệt bản Microsoft Store (gói MSIX) với bản cài bằng WindowIsland-Setup.exe.
/// Bản Store do Windows quản lý: thư mục dữ liệu, khởi động cùng Windows và cập nhật đều đi đường riêng.
/// </summary>
internal static partial class Packaged
{
    private const int NoPackage = 15700; // APPMODEL_ERROR_NO_PACKAGE

    public static bool IsStore { get; } = HasPackage();

    public static string DataFolder { get; } = FindDataFolder();

    private static unsafe bool HasPackage()
    {
        uint length = 0;
        return GetCurrentPackageFullName(&length, null) != NoPackage;
    }

    private static string FindDataFolder()
    {
        var normal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DynamicIsland");
        if (!IsStore) return normal;

        var own = Path.Combine(ApplicationData.Current.LocalFolder.Path, "DynamicIsland");
        if (Directory.Exists(own) || !Directory.Exists(normal)) return own;

        // Lần đầu chạy bản Store trên máy từng dùng bản thường: chép ghi chú và cài đặt sang, bản cũ giữ nguyên.
        try
        {
            var copying = own + ".new";
            Directory.CreateDirectory(copying);
            foreach (var file in Directory.GetFiles(normal, "*.json")) File.Copy(file, Path.Combine(copying, Path.GetFileName(file)), overwrite: true);
            Directory.Move(copying, own);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* không chép được thì bắt đầu với dữ liệu trống */ }
        return own;
    }

    [LibraryImport("kernel32.dll")]
    private static unsafe partial int GetCurrentPackageFullName(uint* length, char* name);
}
