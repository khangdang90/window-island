namespace DynamicIsland.Core;

/// <summary>Các đoạn văn bản copy gần nhất. Chỉ nằm trong RAM, không bao giờ ghi ra đĩa.</summary>
public sealed class ClipboardHistory
{
    public const int Capacity = 20;
    public const int MaxLength = 100_000;

    private readonly List<string> _items = [];
    public IReadOnlyList<string> Items => _items;

    /// <returns>true nếu danh sách thay đổi.</returns>
    public bool Add(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength) return false;
        if (_items.Count > 0 && _items[0] == text) return false;

        _items.Remove(text);
        _items.Insert(0, text);
        if (_items.Count > Capacity) _items.RemoveAt(Capacity);
        return true;
    }

    public void Remove(string text) => _items.Remove(text);
    public void Clear() => _items.Clear();
}

/// <summary>Khay file: chỉ giữ đường dẫn, không copy, không di chuyển, không xóa file gốc.</summary>
public sealed class FileTray
{
    public List<string> Paths { get; set; } = [];

    public void Add(IEnumerable<string> paths)
    {
        foreach (var path in paths)
            if (!Paths.Contains(path, StringComparer.OrdinalIgnoreCase)) Paths.Add(path);
    }

    public void Remove(string path) => Paths.Remove(path);
    public void Clear() => Paths.Clear();
}
