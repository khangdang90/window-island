using System.Globalization;
using System.Text;

namespace DynamicIsland.Core;

public sealed class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    public DateTime UpdatedUtc { get; set; }
}

public sealed class NoteBook
{
    /// <summary>Ghi chú mới nhất đứng đầu.</summary>
    public List<Note> Notes { get; set; } = [];

    public Note Add(DateTime nowUtc)
    {
        var note = new Note { UpdatedUtc = nowUtc };
        Notes.Insert(0, note);
        return note;
    }

    /// <summary>Xóa và trả về vị trí cũ (để hoàn tác), hoặc -1 nếu không tìm thấy.</summary>
    public int Delete(Note note)
    {
        var index = Notes.IndexOf(note);
        if (index >= 0) Notes.RemoveAt(index);
        return index;
    }

    public void Restore(Note note, int index) => Notes.Insert(Math.Clamp(index, 0, Notes.Count), note);

    /// <summary>Tìm không phân biệt hoa thường và dấu: gõ "ghi chu" vẫn ra "Ghi chú".</summary>
    public IEnumerable<Note> Search(string? query)
    {
        var key = Fold(query?.Trim() ?? "");
        return key.Length == 0 ? Notes : Notes.Where(n => Fold(n.Text).Contains(key, StringComparison.Ordinal));
    }

    private static string Fold(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            var lower = char.ToLowerInvariant(c);
            result.Append(lower == 'đ' ? 'd' : lower);
        }
        return result.ToString();
    }
}
