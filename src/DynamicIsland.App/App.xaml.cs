using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIsland.App.Services;
using DynamicIsland.App.ViewModels;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;

namespace DynamicIsland.App;

public partial class App : Application
{
    // "Local\" giới hạn trong phiên đăng nhập hiện tại, nên mỗi người dùng Windows có island riêng.
    private const string MutexName = @"Local\DynamicIsland.Instance";
    private const string OpenEventName = @"Local\DynamicIsland.Open";
    private const string QuitEventName = @"Local\DynamicIsland.Quit";

    private static string DataFolder => Packaged.DataFolder;

    private Mutex? _instance;
    private EventWaitHandle? _openEvent, _quitEvent;
    private TaskbarIcon? _icon;
    private IslandWindow? _window;
    private MainViewModel? _vm;

    public bool IsQuitting { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnCrash;
        Lang.Use("vi");

        // Người dùng tắt "Hiệu ứng trong suốt" trong Windows thì dùng nền đặc thay cho kính.
        if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) is 0)
        {
            Resources["Island"] = Resources["SolidIsland"];
            Resources["Glass"] = Resources["Surface"];
        }

        if (e.Args is ["--demo", var state, .. var rest]) { StartDemo(state, rest.FirstOrDefault() ?? "vi", rest.ElementAtOrDefault(1)); return; }
        if (e.Args is ["--quit"]) { QuitRunning(); Shutdown(); return; }

        _instance = new Mutex(true, MutexName, out var isFirst);
        _openEvent = new EventWaitHandle(false, EventResetMode.AutoReset, OpenEventName);
        _quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName);
        if (!isFirst)
        {
            _openEvent.Set(); // đã có một island đang chạy: bảo nó mở ra rồi thôi
            _instance.Dispose();
            _instance = null;
            Shutdown();
            return;
        }

        AppData data;
        try { data = new AppData(DataFolder); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"{Lang.T("ReadFailed", DataFolder)}\n\n{error.Message}", "Window Island", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        Lang.Use(data.Settings.Language);
        var media = new MediaService(Dispatcher);
        _vm = new MainViewModel(data, media);
        _vm.Settings.QuitRequested += Quit;
        _window = new IslandWindow(_vm, data);
        _window.Show();
        CreateTrayIcon();

        Listen(_openEvent, () => _window.Open());
        Listen(_quitEvent, Quit);
        StartMedia(media, _vm);
        Task.Run(UpdateService.DeleteOldDownloads);
    }

    private static async void StartMedia(MediaService media, MainViewModel vm)
    {
        try { await media.StartAsync(); }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or TypeLoadException) { vm.Media.ShowUnavailable(); }
    }

    private void Listen(EventWaitHandle signal, Action action) =>
        ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => Dispatcher.BeginInvoke(action), null, Timeout.Infinite, executeOnlyOnce: false);

    private void CreateTrayIcon()
    {
        var menu = new ContextMenu();
        var open = Item(() => _window!.Open());
        var hide = Item(() => _window!.SetHidden(!_window.IsHiddenByUser));
        var settings = Item(() => _window!.Open("settings"));
        var quit = Item(Quit);
        foreach (object item in new object[] { open, hide, settings, new Separator(), quit }) menu.Items.Add(item);

        // Đặt chữ mỗi lần mở menu để luôn đúng ngôn ngữ và trạng thái ẩn/hiện hiện tại.
        menu.Opened += (_, _) =>
        {
            open.Header = Lang.T("OpenIsland");
            hide.Header = Lang.T(_window!.IsHiddenByUser ? "ShowIsland" : "HideIsland");
            settings.Header = Lang.T("TabSettings");
            quit.Header = Lang.T("Quit");
        };

        _icon = new TaskbarIcon
        {
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")),
            ToolTipText = $"Window Island {SettingsViewModel.Version}",
            ContextMenu = menu,
        };
        _icon.TrayLeftMouseUp += (_, _) => _window!.Open();

        static MenuItem Item(Action action)
        {
            var item = new MenuItem();
            item.Click += (_, _) => action();
            return item;
        }
    }

    private void StartDemo(string state, string language, string? picture)
    {
        var data = Demo.CreateData(state, language == "en");
        data.Settings.Language = language;
        Lang.Use(language);
        _vm = new MainViewModel(data, null) { IsDemo = true };
        Demo.Fill(_vm, language == "en");
        _window = new IslandWindow(_vm, data);
        _window.Show();
        Demo.Show(_vm, _window, state);
        if (picture is not null) Demo.SavePicture(_window, picture, Quit);
    }

    /// <summary>Bộ cài gọi "--quit" để app tự lưu và đóng trước khi thay hoặc xóa file.</summary>
    private static void QuitRunning()
    {
        if (!EventWaitHandle.TryOpenExisting(QuitEventName, out var quit)) return;
        // Phải chờ tiến trình kết thúc hẳn, nếu không file .exe vẫn bị khóa.
        var session = Process.GetCurrentProcess().SessionId;
        var running = Process.GetProcessesByName("DynamicIsland").Where(p => p.Id != Environment.ProcessId && p.SessionId == session).ToList();
        using (quit) quit.Set();
        foreach (var process in running) process.WaitForExit(5000);
    }

    private void Quit()
    {
        IsQuitting = true;
        Shutdown();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _vm?.Notes.Flush();
        _vm?.Stats.Finish();
        IsQuitting = true; // không để cửa sổ chặn việc tắt máy
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _vm?.Notes.Flush();
        _vm?.Stats.Finish();
        _icon?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Gặp lỗi không lường trước: lưu ghi chú, ghi nhật ký rồi đóng, thay vì chạy tiếp ở trạng thái hỏng.</summary>
    private void OnCrash(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        DispatcherUnhandledException -= OnCrash;
        var log = Path.Combine(DataFolder, "error.log");
        try
        {
            _vm?.Notes.Flush();
            Directory.CreateDirectory(DataFolder);
            File.AppendAllText(log, $"{DateTime.UtcNow:u} {e.Exception}\n\n");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* không ghi được nhật ký thì vẫn báo lỗi bên dưới */ }

        if (_vm?.IsDemo != true)
            MessageBox.Show($"{Lang.T("Crashed")}\n\n{e.Exception.Message}\n\n{Lang.T("Details", log)}", "Window Island", MessageBoxButton.OK, MessageBoxImage.Error);
        IsQuitting = true;
        Shutdown(1);
    }
}
