using System.Text.Json;

namespace DynamicIsland.Core;

/// <summary>Đọc/ghi một đối tượng ra file JSON sao cho không bao giờ để lại file ghi dở.</summary>
public sealed class JsonStore<T>(string path) where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>
    /// File chưa có thì trả về giá trị mặc định. File hỏng thì đổi tên thành .bak để còn cứu được.
    /// Lỗi đọc đĩa (file bị khóa, không có quyền) được ném ra: nếu nuốt lỗi, lần lưu sau sẽ ghi đè dữ liệu thật.
    /// </summary>
    public T Load()
    {
        if (!File.Exists(path)) return new T();

        var json = File.ReadAllText(path);
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException("Nội dung là null.");
        }
        catch (JsonException)
        {
            File.Move(path, $"{path}.{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.bak");
            return new T();
        }
    }

    public void Save(T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        // Ghi ra file tạm trước rồi mới thay thế: mất điện giữa chừng thì file cũ vẫn nguyên.
        var temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
        {
            JsonSerializer.Serialize(stream, value, Options);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temp, path, overwrite: true);
    }
}
