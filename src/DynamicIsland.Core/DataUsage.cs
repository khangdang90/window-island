namespace DynamicIsland.Core;

public sealed class DayUsage
{
    public DateOnly Day { get; set; }
    public long Down { get; set; }
    public long Up { get; set; }
}

/// <summary>Lượng data mạng theo từng ngày (giờ địa phương), ngày mới nhất đứng đầu.</summary>
public sealed class DataUsage
{
    public const int MaxDays = 366;

    public List<DayUsage> Days { get; set; } = [];

    public DayUsage On(DateOnly day) => Days.Find(d => d.Day == day) ?? new DayUsage { Day = day };

    public void Add(DateOnly day, long down, long up)
    {
        if (down == 0 && up == 0) return;
        var usage = On(day);
        usage.Down += down;
        usage.Up += up;
        if (Days.Contains(usage)) return;

        // Đổi múi giờ hoặc chỉnh giờ máy có thể lùi lại một ngày, nên không thể cứ thêm lên đầu.
        var index = Days.FindIndex(d => d.Day < day);
        Days.Insert(index < 0 ? Days.Count : index, usage);
        if (Days.Count > MaxDays) Days.RemoveAt(Days.Count - 1);
    }
}
