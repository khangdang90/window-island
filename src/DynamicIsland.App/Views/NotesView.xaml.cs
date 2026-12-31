using System.Windows.Controls;
using System.Windows.Threading;
using DynamicIsland.App.ViewModels;

namespace DynamicIsland.App.Views;

public partial class NotesView : UserControl
{
    private NotesViewModel? _viewModel;

    public NotesView()
    {
        InitializeComponent();
        // View được tạo lại mỗi lần đổi tab, nên phải gỡ sự kiện khi rời đi.
        Loaded += (_, _) =>
        {
            _viewModel = (NotesViewModel)DataContext;
            _viewModel.EditRequested += FocusEditor;
        };
        Unloaded += (_, _) => { if (_viewModel is not null) _viewModel.EditRequested -= FocusEditor; };
    }

    private void FocusEditor() => Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
    {
        Editor.Focus();
        Editor.CaretIndex = Editor.Text.Length;
    });
}
