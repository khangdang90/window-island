using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DynamicIsland.App.ViewModels;

namespace DynamicIsland.App.Views;

public partial class ShelfView : UserControl
{
    private Point _pressed;
    private FileRow? _candidate;

    /// <summary>Đang kéo file từ khay ra ngoài; cửa sổ dùng cờ này để không nhận lại chính file đó.</summary>
    public static bool IsDraggingOut { get; private set; }

    public ShelfView() => InitializeComponent();

    private void OnFilePressed(object sender, MouseButtonEventArgs e)
    {
        var row = (FileRow)((FrameworkElement)sender).DataContext;
        if (e.ClickCount == 2)
        {
            _candidate = null;
            ((ShelfViewModel)DataContext).OpenFileCommand.Execute(row);
            return;
        }
        _candidate = row;
        _pressed = e.GetPosition(this);
    }

    private void OnFileMoved(object sender, MouseEventArgs e)
    {
        if (_candidate is null || e.LeftButton != MouseButtonState.Pressed) return;
        var moved = e.GetPosition(this) - _pressed;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        var data = new DataObject(DataFormats.FileDrop, new[] { _candidate.Path });
        _candidate = null;
        IsDraggingOut = true;
        // Không cho phép Move, nên nơi nhận không thể dời file gốc đi.
        try { DragDrop.DoDragDrop(this, data, DragDropEffects.Copy | DragDropEffects.Link); }
        finally { IsDraggingOut = false; }
    }
}
