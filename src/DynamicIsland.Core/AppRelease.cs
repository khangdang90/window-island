using System.Text.Json;

namespace DynamicIsland.Core;

/// <summary>Một bản phát hành: số phiên bản, nơi có bộ cài (link GitHub hoặc đường dẫn file) và mã SHA-256 để đối chiếu.</summary>
public sealed record AppRelease(Version Version, string Location, string Sha256, bool IsFile = false)
{
    public const string FileName = "WindowIsland-Setup.exe";

    /// <summary>Nhận cả tên có số phiên bản, vd. WindowIsland-Setup-1.7.0.exe, để cất nhiều bản trong một thư mục.</summary>
    public static bool IsSetupFile(string? name) =>
        name is not null && name.StartsWith("WindowIsland-Setup", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Đọc câu trả lời của GitHub (releases/latest). Trả về null nếu thiếu thông tin,
    /// hoặc nếu link không nằm dưới <paramref name="trustedPrefix"/>: thà không cập nhật còn hơn chạy file lạ.
    /// </summary>
    public static AppRelease? Parse(string json, string trustedPrefix)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (!Version.TryParse(root.GetProperty("tag_name").GetString()?.TrimStart('v'), out var version)) return null;

            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                if (!IsSetupFile(asset.GetProperty("name").GetString())) continue;
                var url = asset.GetProperty("browser_download_url").GetString() ?? "";
                var digest = asset.GetProperty("digest").GetString() ?? "";
                if (!url.StartsWith(trustedPrefix, StringComparison.Ordinal) || !digest.StartsWith("sha256:", StringComparison.Ordinal)) return null;
                return new AppRelease(version, url, digest["sha256:".Length..]);
            }
            return null;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    /// <summary>So ba số đầu, vì phiên bản của file .exe có thêm số thứ tư (1.7.0.0).</summary>
    public bool IsNewerThan(Version current) =>
        new Version(Version.Major, Version.Minor, Math.Max(0, Version.Build)) > new Version(current.Major, current.Minor, Math.Max(0, current.Build));
}
