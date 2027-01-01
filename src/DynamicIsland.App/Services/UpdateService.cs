using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using DynamicIsland.Core;

namespace DynamicIsland.App.Services;

/// <summary>Tìm bộ cài mới trong USB, thư mục đã chọn hoặc trên GitHub Releases, lấy về rồi chạy. Chỉ chạy khi người dùng bấm nút.</summary>
internal static class UpdateService
{
    // Hai địa chỉ nằm trong Directory.Build.props; lúc thử nghiệm máy build thay bằng máy chủ của nó.
    private static readonly string Feed = Metadata("UpdateFeed");
    private static readonly string Downloads = Metadata("UpdateDownloads");
    private const string TempPrefix = "dynamic-island-update-";
    private static readonly TimeSpan Stalled = TimeSpan.FromSeconds(60);

    private static readonly HttpClient Http = CreateClient();
    private static readonly Version Current = typeof(UpdateService).Assembly.GetName().Version!;

    /// <summary>Bản mới nhất nằm ngay trong ổ USB đang cắm hoặc trong thư mục đã chọn; null nếu không có bản nào mới hơn.</summary>
    public static AppRelease? FindInFolders(string chosen)
    {
        var folders = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Removable && d.IsReady).Select(d => d.RootDirectory.FullName).ToList();
        if (chosen.Length > 0) folders.Add(chosen);

        var newest = folders.Where(Directory.Exists).SelectMany(Directory.EnumerateFiles).Where(f => AppRelease.IsSetupFile(Path.GetFileName(f)))
            .Select(ReadFile).OfType<AppRelease>().Where(r => r.IsNewerThan(Current)).MaxBy(r => r.Version);
        return newest is null ? null : newest with { Sha256 = HashFile(newest.Location) };
    }

    private static AppRelease? ReadFile(string path)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        if (info.ProductName?.Trim() != "Window Island") return null; // file khác trùng tên
        return new AppRelease(new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart), path, "", IsFile: true);
    }

    /// <returns>Bản mới hơn trên GitHub, hoặc null nếu đang dùng bản mới nhất.</returns>
    public static async Task<AppRelease?> FindOnGitHubAsync()
    {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var response = await Http.GetAsync(Feed, stop.Token);
        if (response.StatusCode == HttpStatusCode.NotFound) return null; // chưa phát hành bản nào
        response.EnsureSuccessStatusCode();
        var release = AppRelease.Parse(await response.Content.ReadAsStringAsync(stop.Token), Downloads)
            ?? throw new InvalidDataException("Release information is not usable.");
        return release.IsNewerThan(Current) ? release : null;
    }

    /// <summary>Tải hoặc chép bộ cài về máy, đối chiếu SHA-256 rồi mới chạy. Bộ cài tự đóng app này và mở bản mới.</summary>
    public static async Task InstallAsync(AppRelease release, IProgress<int> progress)
    {
        var folder = Directory.CreateTempSubdirectory(TempPrefix).FullName;
        var setup = Path.Combine(folder, AppRelease.FileName);
        if (release.IsFile) await Task.Run(() => File.Copy(release.Location, setup)); // chép ra trước để rút USB giữa chừng không sao
        else await DownloadAsync(release.Location, setup, progress);

        var hash = await Task.Run(() => HashFile(setup));
        if (!hash.Equals(release.Sha256, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The setup file is damaged.");

        // !startup: giữ nguyên lựa chọn "Khởi động cùng Windows" hiện tại, không bật lại theo lần cài trước.
        Process.Start(new ProcessStartInfo(setup, "/SILENT /SUPPRESSMSGBOXES /MERGETASKS=!startup /OPEN=1") { UseShellExecute = true });
    }

    /// <summary>Xóa bộ cài của những lần cập nhật trước. Bộ cài còn đang chạy thì bị khóa, để lần mở app sau xóa.</summary>
    public static void DeleteOldDownloads()
    {
        foreach (var folder in Directory.GetDirectories(Path.GetTempPath(), TempPrefix + "*"))
        {
            try { Directory.Delete(folder, recursive: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }

    private static async Task DownloadAsync(string url, string path, IProgress<int> progress)
    {
        // Mạng trên tàu có thể rất chậm: không giới hạn tổng thời gian, chỉ bỏ cuộc khi 60 giây không nhận được gì.
        using var stop = new CancellationTokenSource(Stalled);
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop.Token);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength ?? 0;

        await using var from = await response.Content.ReadAsStreamAsync(stop.Token);
        await using var to = File.Create(path);
        var buffer = new byte[81920];
        long done = 0;
        int read;
        while ((read = await from.ReadAsync(buffer, stop.Token)) > 0)
        {
            stop.CancelAfter(Stalled);
            await to.WriteAsync(buffer.AsMemory(0, read), stop.Token);
            done += read;
            if (total > 0) progress.Report((int)(100 * done / total));
        }
    }

    private static string HashFile(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }

    public static void OpenStore() => Process.Start(new ProcessStartInfo("ms-windows-store://downloadsandupdates") { UseShellExecute = true });

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = Stalled };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DynamicIsland"); // GitHub bắt buộc có User-Agent
        return client;
    }

    private static string Metadata(string key) =>
        typeof(UpdateService).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == key).Value!;
}
