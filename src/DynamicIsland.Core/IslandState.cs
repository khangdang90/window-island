namespace DynamicIsland.Core;

public enum IslandMode { Collapsed, Peek, Expanded, Alert }

/// <summary>
/// Quyết định island đang ở trạng thái nào. Ưu tiên: Mở đầy đủ > Thông báo > Xem nhanh > Thu gọn.
/// Đang mở đầy đủ mà có nhắc việc thì vẫn giữ nguyên (thông báo hiện thành một dải) để không ngắt việc gõ ghi chú.
/// </summary>
public sealed class IslandState
{
    private bool _hovering, _expanded, _alerting;

    public IslandMode Mode { get; private set; } = IslandMode.Collapsed;
    public event Action? Changed;

    public void SetHover(bool value) { _hovering = value; Update(); }
    public void SetAlert(bool value) { _alerting = value; Update(); }
    public void Expand() { _expanded = true; Update(); }

    /// <summary>Thu gọn hẳn, kể cả khi chuột còn ở trên; phải rê ra rồi vào lại mới mở tiếp.</summary>
    public void Collapse() { _expanded = false; _hovering = false; Update(); }

    private void Update()
    {
        var mode = _expanded ? IslandMode.Expanded
            : _alerting ? IslandMode.Alert
            : _hovering ? IslandMode.Peek
            : IslandMode.Collapsed;
        if (mode == Mode) return;
        Mode = mode;
        Changed?.Invoke();
    }
}
