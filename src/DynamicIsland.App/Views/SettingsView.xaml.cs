using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using DynamicIsland.App.ViewModels;
using DynamicIsland.Core;
using Microsoft.Win32;

namespace DynamicIsland.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        // View được tạo lại mỗi lần mở tab, nên phải gỡ sự kiện khi rời đi.
        SettingsViewModel? subscribed = null;
        Loaded += (_, _) => { subscribed = ViewModel; subscribed.UpdateChecked += ShowUpdateMenu; };
        Unloaded += (_, _) => { if (subscribed is not null) subscribed.UpdateChecked -= ShowUpdateMenu; subscribed = null; };
    }

    private SettingsViewModel ViewModel => (SettingsViewModel)DataContext;

    private void ShowUpdateMenu(AppRelease? release, IReadOnlyList<string> notes)
    {
        var viewModel = ViewModel;
        var menu = new ContextMenu { Style = (Style)FindResource("DarkMenu"), PlacementTarget = UpdateButton, Placement = PlacementMode.Top };
        foreach (var note in notes) Add(note, null);
        if (release is not null) Add(Lang.T("UpdateNow"), () => viewModel.InstallUpdateCommand.Execute(release));
        if (viewModel.UpdateFolder.Length > 0) Add(Lang.T("UpdateFolder", viewModel.UpdateFolder), null);
        Add(Lang.T("ChooseFolder"), () => ChooseFolder(viewModel));
        menu.IsOpen = true;

        void Add(string text, Action? action)
        {
            var item = new MenuItem { Header = text, ToolTip = text, IsEnabled = action is not null, Style = (Style)FindResource("DarkMenuItem") };
            item.Click += (_, _) => action?.Invoke();
            menu.Items.Add(item);
        }
    }

    private static void ChooseFolder(SettingsViewModel viewModel)
    {
        var dialog = new OpenFolderDialog { Title = Lang.T("ChooseFolderTitle", AppRelease.FileName) };
        if (dialog.ShowDialog() == true) viewModel.UpdateFolder = dialog.FolderName;
    }

    private void OnHotkeyFocus(object sender, KeyboardFocusChangedEventArgs e) => ViewModel.SuspendHotkey?.Invoke();
    private void OnHotkeyBlur(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is SettingsViewModel viewModel) viewModel.ApplyHotkey();
    }

    private void OnHotkeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var pressed = Keyboard.Modifiers;

        // Để Esc và Tab hoạt động bình thường, nếu không người dùng bàn phím sẽ bị kẹt trong ô này.
        if (key is Key.Escape || (key is Key.Tab && (pressed & ~ModifierKeys.Shift) == 0)) return;
        e.Handled = true;

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.ImeProcessed or Key.DeadCharProcessed) return;

        // Phím đơn (hoặc chỉ kèm Shift) sẽ chặn việc gõ chữ ở mọi app khác.
        if ((pressed & ~ModifierKeys.Shift) == 0) return;

        // ModifierKeys của WPF có cùng giá trị bit với MOD_ALT/CONTROL/SHIFT/WIN của Windows.
        ViewModel.SetHotkey((uint)pressed, (uint)KeyInterop.VirtualKeyFromKey(key));
    }
}
