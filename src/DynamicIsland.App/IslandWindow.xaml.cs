using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DynamicIsland.App.Services;
using DynamicIsland.App.ViewModels;
using DynamicIsland.App.Views;
using DynamicIsland.Core;
using Microsoft.Win32;

namespace DynamicIsland.App;

/// <summary>
/// Cửa sổ trong suốt có kích thước cố định, dán ở cạnh trên màn hình. Chỉ viên thuốc bên trong co giãn;
/// vùng trong suốt để chuột bấm xuyên xuống app bên dưới.
/// </summary>
public partial class IslandWindow : Window
{
    public const double WindowWidth = 640, WindowHeight = 440, MinPillWidth = 24 + 132;

    private static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        "Radius", typeof(double), typeof(IslandWindow),
        new(17.0, (d, e) => ((IslandWindow)d).Pill.CornerRadius = new((double)e.NewValue)));

    private readonly MainViewModel _vm;
    private readonly AppData _data;
    private readonly AlarmSound _sound = new();
    private readonly DispatcherTimer _tick = new(DispatcherPriority.Normal);
    private readonly DispatcherTimer _hover = new();
    private nint _hwnd, _previousWindow;
    private HotkeyService? _hotkey;
    private ClipboardService? _clipboard;
    private Native.Screen? _screen;
    private bool _hiddenByUser, _covered, _hoverTarget;
    private double? _pressedX; // vị trí chuột lúc nhấn xuống, theo pixel màn hình
    private bool _moving;
    private long _lastTouched;

    public IslandWindow(MainViewModel vm, AppData data)
    {
        _vm = vm;
        _data = data;
        DataContext = vm;
        InitializeComponent();
        Width = WindowWidth;
        Height = WindowHeight;

        vm.State.Changed += OnModeChanged;
        vm.PropertyChanged += OnContentChanged;
        vm.Alarms.PropertyChanged += OnContentChanged;
        vm.Settings.PropertyChanged += OnContentChanged;
        vm.Alarms.RingStarted += OnRingStarted;
        vm.Alarms.RingHandled += _sound.Stop;
        vm.Settings.PlacementChanged += Place;
        vm.Settings.HideRequested += () => SetHidden(true);

        Pill.SizeChanged += (_, _) => ShiftPill();
        _hover.Tick += (_, _) => { _hover.Stop(); _vm.State.SetHover(_hoverTarget); };
        _tick.Tick += (_, _) => OnTick();
        ApplyMode(animate: false);
    }

    public bool IsHiddenByUser => _hiddenByUser;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_hwnd)!.AddHook(OnMessage);
        SetCanActivate(false);
        Place();

        if (!_vm.IsDemo)
        {
            _hotkey = new HotkeyService(_hwnd);
            _vm.Settings.TryRegisterHotkey = _hotkey.Register;
            _vm.Settings.SuspendHotkey = _hotkey.Unregister;
            _vm.Settings.ApplyHotkey();

            _clipboard = new ClipboardService(_hwnd, _vm.Shelf.AddClip);
            _clipboard.SetEnabled(_data.Settings.ClipboardEnabled);
            _vm.Settings.ClipboardChanged += _clipboard.SetEnabled;
        }

        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        SystemEvents.TimeChanged += OnTimeChanged;
        _tick.Start(); // nhịp đầu chạy ngay sau khi cửa sổ hiện xong
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        SystemEvents.TimeChanged -= OnTimeChanged;
        _tick.Stop();
        _sound.Stop();
        _hotkey?.Dispose();
        _clipboard?.Dispose();
        base.OnClosed(e);
    }

    // ---------------------------------------------------------------- Mở, đóng, ẩn

    /// <summary>Mở đầy đủ và nhận bàn phím.</summary>
    public void Open(string? tab = null)
    {
        if (tab is not null) _vm.SelectTab(tab);
        _covered = false;
        SetHidden(false);

        var foreground = Native.GetForegroundWindow();
        if (foreground != _hwnd) _previousWindow = foreground;
        _lastTouched = Environment.TickCount64;
        _vm.State.Expand();
        Activate();
        Native.SetForegroundWindow(_hwnd);
        if (Keyboard.FocusedElement is null) Keyboard.Focus(this);
    }

    public void Toggle()
    {
        if (_vm.State.Mode == IslandMode.Expanded) _vm.State.Collapse();
        else Open();
    }

    public void SetHidden(bool hidden)
    {
        _hiddenByUser = hidden;
        if (hidden) _vm.State.Collapse();
        UpdateVisibility();
    }

    private void UpdateVisibility()
    {
        // Chuông nhắc việc vẫn hiện dù island đang ẩn, nếu không sẽ lỡ việc.
        var show = _vm.Alarms.IsRinging || (!_hiddenByUser && !_covered);
        if (show && !IsVisible) Show();
        else if (!show && IsVisible) Hide();
    }

    private void OnModeChanged()
    {
        var expanded = _vm.State.Mode == IslandMode.Expanded;
        SetCanActivate(expanded);
        if (!expanded)
        {
            _vm.Notes.Flush();
            // Trả bàn phím về app đang dùng trước đó, trừ khi người dùng đã tự chuyển sang app khác.
            if (_previousWindow != 0 && Native.GetForegroundWindow() == _hwnd) Native.SetForegroundWindow(_previousWindow);
            _previousWindow = 0;
        }
        ApplyMode(animate: true);
    }

    /// <summary>Khi chưa mở đầy đủ, bấm vào island không được cướp bàn phím của app đang gõ.</summary>
    private void SetCanActivate(bool value)
    {
        if (_hwnd == 0) return;
        var style = Native.GetWindowLong(_hwnd, Native.GWL_EXSTYLE) | Native.WS_EX_TOOLWINDOW;
        style = value ? style & ~Native.WS_EX_NOACTIVATE : style | Native.WS_EX_NOACTIVATE;
        Native.SetWindowLong(_hwnd, Native.GWL_EXSTYLE, style);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (_vm.State.Mode == IslandMode.Expanded && !ShelfView.IsDraggingOut && !_vm.IsDemo) _vm.State.Collapse();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape)
        {
            _vm.State.Collapse();
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key - Key.D1 is var index and >= 0 && index < _vm.Tabs.Count)
        {
            _vm.SelectedTab = _vm.Tabs[index];
            e.Handled = true;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Alt+F4 chỉ thu gọn; thoát hẳn thì dùng menu.
        if (Application.Current is App { IsQuitting: false })
        {
            e.Cancel = true;
            _vm.State.Collapse();
        }
        base.OnClosing(e);
    }

    // ---------------------------------------------------------------- Chuột, kéo thả

    private void OnPointerEnter(object sender, MouseEventArgs e) => ScheduleHover(true, 150);
    private void OnPointerLeave(object sender, MouseEventArgs e) => ScheduleHover(false, 250);

    private void ScheduleHover(bool target, int delay)
    {
        if (_moving) return;
        _hoverTarget = target;
        _hover.Stop();
        _hover.Interval = TimeSpan.FromMilliseconds(delay);
        _hover.Start();
    }

    // Bấm rồi thả tại chỗ thì mở; giữ và kéo ngang thì dời viên thuốc dọc cạnh trên.
    private void OnPress(object sender, MouseButtonEventArgs e)
    {
        if (_vm.State.Mode is not (IslandMode.Collapsed or IslandMode.Peek)) return;
        _pressedX = Native.MessageCursorX();
        Hot.CaptureMouse();
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (_pressedX is not { } start || _screen is not { } screen) return;
        var x = Native.MessageCursorX(); // không dùng e.GetPosition: nó tính theo cửa sổ, mà cửa sổ đang dời
        if (!_moving)
        {
            if (Math.Abs(x - start) < 6 * screen.Scale) return;
            _moving = true;
            _hover.Stop();
            _vm.State.SetHover(false); // kéo ở dạng thu gọn thì mới vào được sát góc
        }
        var offset = (x - (screen.Work.Left + screen.Work.Right) / 2.0) / screen.Scale;
        _vm.Settings.MoveTo(Math.Abs(offset) < 12 ? 0 : offset); // gần giữa thì hút vào chính giữa
    }

    private void OnRelease(object sender, MouseButtonEventArgs e)
    {
        OnMove(sender, e); // kéo nhanh thì lần di chuột cuối có thể chưa được báo, nên chốt theo vị trí lúc thả
        var clicked = _pressedX is not null && !_moving;
        Hot.ReleaseMouseCapture();
        if (clicked && _vm.State.Mode is (IslandMode.Collapsed or IslandMode.Peek)) Open();
    }

    private void OnReleased(object sender, MouseEventArgs e)
    {
        _pressedX = null;
        if (!_moving) return;
        _moving = false;
        _vm.Settings.SavePlacement();
    }

    private void OnDrag(object sender, DragEventArgs e)
    {
        if (ShelfView.IsDraggingOut || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        _lastTouched = Environment.TickCount64;
        if (_vm.SelectedTab.Key != "shelf") _vm.SelectTab("shelf");
        if (_vm.State.Mode != IslandMode.Expanded) _vm.State.Expand();

        // Chỉ nhận Link/Copy, không bao giờ Move: nếu trả về Move, app nguồn có thể xóa file gốc.
        e.Effects = (e.AllowedEffects & DragDropEffects.Link) != 0 ? DragDropEffects.Link : e.AllowedEffects & DragDropEffects.Copy;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        OnDrag(sender, e);
        if (e.Handled && e.Effects != DragDropEffects.None && e.Data.GetData(DataFormats.FileDrop) is string[] paths)
            _vm.Shelf.AddFiles(paths);
    }

    // ---------------------------------------------------------------- Nhịp mỗi giây

    private void OnTick()
    {
        _vm.Tick(DateTime.UtcNow);
        CollapseWhenAbandoned();
        if (_vm.State.Mode != IslandMode.Expanded && !_vm.IsDemo)
            _covered = TargetScreen(_data.Settings) is { } screen && FullscreenDetector.IsCovered(screen.Bounds);
        UpdateVisibility();
        if (IsVisible)
        {
            Place();
            // App khác cũng "luôn trên cùng" có thể đè lên, nên giành lại chỗ khi đang rảnh.
            if (_vm.State.Mode == IslandMode.Collapsed)
                Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        // Canh đúng lúc sang giây mới để đồng hồ không bị trễ hoặc nhảy giây.
        _tick.Interval = TimeSpan.FromMilliseconds(1005 - DateTime.UtcNow.Millisecond);
        _tick.Start();
    }

    /// <summary>
    /// Mở bằng cách kéo file vào thì cửa sổ không có focus, nên "bấm ra ngoài" không báo về đây.
    /// Khi đó tự thu gọn sau khi chuột rời đi.
    /// </summary>
    private void CollapseWhenAbandoned()
    {
        if (_vm.State.Mode != IslandMode.Expanded || IsActive || _vm.IsDemo) return;
        var now = Environment.TickCount64;
        if (Hot.IsMouseOver || ShelfView.IsDraggingOut) _lastTouched = now;
        else if (now - _lastTouched > 1500) _vm.State.Collapse();
    }

    private void OnRingStarted()
    {
        if (!_vm.IsDemo) _sound.Start();
        UpdateVisibility();
    }

    private nint OnMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == Native.WM_HOTKEY && wParam == HotkeyService.Id) Toggle();
        else if (message == Native.WM_CLIPBOARDUPDATE) _clipboard?.OnClipboardChanged();
        return 0;
    }

    private void OnTimeChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        TimeZoneInfo.ClearCachedData(); // .NET nhớ múi giờ cũ, phải xóa khi người dùng đổi múi giờ
        OnTick();
    });

    private void OnDisplayChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        _vm.Settings.Refresh();
        Place();
    });

    // ---------------------------------------------------------------- Vị trí và hình dạng

    /// <summary>Màn hình đã chọn; nếu đang rút ra thì dùng màn hình chính.</summary>
    internal static Native.Screen? TargetScreen(AppSettings settings)
    {
        var screens = Native.Screens();
        return screens.Find(s => s.Device == settings.Monitor) ?? screens.FirstOrDefault();
    }

    private void Place()
    {
        if (_hwnd == 0 || TargetScreen(_data.Settings) is not { } screen) return;
        _screen = screen;
        ShiftPill();
        var target = ScreenLayout.Place(screen.Work, screen.Scale, WindowWidth, WindowHeight, _data.Settings.HorizontalOffset);
        Native.GetWindowRect(_hwnd, out var current);
        if (current != target)
            Native.SetWindowPos(_hwnd, 0, target.Left, target.Top, target.Width, target.Height, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }

    /// <summary>Đẩy viên thuốc sát mép màn hình; gọi lại mỗi khi nó co giãn để mép đó đứng yên.</summary>
    private void ShiftPill()
    {
        if (_screen is { } screen)
            Shift.X = ScreenLayout.PillShift(screen.Work, screen.Scale, WindowWidth, Pill.ActualWidth, _data.Settings.HorizontalOffset);
    }

    private void OnContentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.ShowMedia) or nameof(AlarmsViewModel.HasCountdown) or nameof(SettingsViewModel.ShowNetwork)) ApplyMode(animate: true);
    }

    private (double Width, double Height, double Radius) Shape() => _vm.State.Mode switch
    {
        IslandMode.Expanded => (600, 400, 34),
        IslandMode.Alert => (460, 76, 34),
        IslandMode.Peek => (440, _vm.ShowMedia ? 142 : 74, 30),
        _ => (CollapsedWidth(), 34, 17),
    };

    /// <summary>Tổng bề rộng các cột đang hiện trong CollapsedView.xaml, cộng viền và lề.</summary>
    private double CollapsedWidth() => MinPillWidth
        + (_vm.ShowMedia ? 60 : 0)
        + (_vm.Alarms.HasCountdown ? 60 : 0)
        + (_vm.Settings.ShowNetwork ? 78 : 0);

    private void ApplyMode(bool animate)
    {
        animate &= SystemParameters.ClientAreaAnimation && IsVisible;
        var (width, height, radius) = Shape();
        Morph(Pill, WidthProperty, width, animate);
        Morph(Pill, HeightProperty, height, animate);
        Morph(this, RadiusProperty, radius, animate);

        var mode = _vm.State.Mode;
        Fade(Dense, mode != IslandMode.Collapsed, animate: false);
        Fade(Collapsed, mode == IslandMode.Collapsed, animate);
        Fade(Peek, mode == IslandMode.Peek, animate);
        Fade(Expanded, mode == IslandMode.Expanded, animate);
        Fade(Alert, mode == IslandMode.Alert, animate);
    }

    private static void Morph(FrameworkElement target, DependencyProperty property, double to, bool animate)
    {
        var from = (double)target.GetValue(property);
        target.BeginAnimation(property, null);
        target.SetValue(property, to);
        if (!animate || double.IsNaN(from) || from == to) return;
        // Giá trị thật đã là "to"; animation chỉ phủ lên tạm thời rồi tự gỡ.
        target.BeginAnimation(property, new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(320))
        {
            EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop,
        });
    }

    private static void Fade(UIElement view, bool show, bool animate)
    {
        if (show == (view.Visibility == Visibility.Visible)) return;
        view.BeginAnimation(OpacityProperty, null);
        // Nội dung cũ biến mất ngay, nội dung mới hiện dần: tránh hai lớp chữ chồng nhau.
        view.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show && animate)
            view.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
            {
                BeginTime = TimeSpan.FromMilliseconds(60), FillBehavior = FillBehavior.Stop,
            });
    }
}
