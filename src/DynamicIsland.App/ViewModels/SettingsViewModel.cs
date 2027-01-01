using System.ComponentModel;
using System.IO;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private const int OffsetStep = 40;
    private readonly AppData _data;

    [ObservableProperty] public partial string MonitorText { get; private set; } = "";
    [ObservableProperty] public partial string OffsetText { get; private set; } = "";
    [ObservableProperty] public partial string HotkeyText { get; private set; } = "";
    [ObservableProperty] public partial string HotkeyError { get; private set; } = "";
    /// <summary>Tình hình cập nhật, hiện thay cho dòng phiên bản khi có nội dung.</summary>
    [ObservableProperty] public partial string UpdateMessage { get; private set; } = "";

    /// <summary>Số phiên bản lấy từ Directory.Build.props, chỉ cần sửa ở đó.</summary>
    public static string Version { get; } = typeof(SettingsViewModel).Assembly.GetName().Version!.ToString(3);

    public event Action? PlacementChanged;
    public event Action<bool>? ClipboardChanged;
    public event Action? LanguageChanged;
    public event Action? HideRequested;
    public event Action? QuitRequested;

    /// <summary>Cửa sổ gán vào: thử đăng ký phím tắt, trả về false nếu đã bị app khác chiếm.</summary>
    public Func<uint, uint, bool>? TryRegisterHotkey { get; set; }

    /// <summary>Tạm nhả phím tắt trong lúc người dùng đang bấm thử tổ hợp mới.</summary>
    public Action? SuspendHotkey { get; set; }

    public SettingsViewModel(AppData data)
    {
        _data = data;
        HotkeyText = HotkeyService.Describe(data.Settings.HotkeyModifiers, data.Settings.HotkeyKey);
        InstallUpdateCommand.PropertyChanged += (_, _) => UpdateCommand.NotifyCanExecuteChanged(); // khóa nút Cập nhật trong lúc đang tải
        Refresh();
    }

    public bool IsEnglish
    {
        get => Lang.IsEnglish;
        set
        {
            if (value == Lang.IsEnglish) return;
            _data.Settings.Language = value ? "en" : "vi";
            _data.SaveSettings();
            Lang.Use(_data.Settings.Language);
            Refresh();
            ApplyHotkey(); // viết lại thông báo lỗi phím tắt nếu đang có
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsVietnamese));
            OnPropertyChanged(nameof(UpdateHint));
            if (!UpdateCommand.IsRunning && !InstallUpdateCommand.IsRunning) UpdateMessage = "";
            LanguageChanged?.Invoke();
        }
    }

    public bool IsVietnamese { get => !IsEnglish; set => IsEnglish = !value; }

    public bool RunAtStartup
    {
        get => StartupService.IsEnabled;
        set { StartupService.IsEnabled = value; OnPropertyChanged(); }
    }

    public bool ClipboardEnabled
    {
        get => _data.Settings.ClipboardEnabled;
        set
        {
            _data.Settings.ClipboardEnabled = value;
            _data.SaveSettings();
            OnPropertyChanged();
            ClipboardChanged?.Invoke(value);
        }
    }

    public bool ShowNetwork
    {
        get => _data.Settings.ShowNetwork;
        set
        {
            _data.Settings.ShowNetwork = value;
            _data.SaveSettings();
            OnPropertyChanged();
        }
    }

    public bool ShowMusic
    {
        get => _data.Settings.ShowMusic;
        set
        {
            _data.Settings.ShowMusic = value;
            _data.SaveSettings();
            OnPropertyChanged();
        }
    }

    /// <summary>Cập nhật tên màn hình, gọi lại khi cắm/rút màn hình.</summary>
    public void Refresh()
    {
        var screens = Native.Screens();
        var index = Math.Max(0, screens.FindIndex(s => s.Device == _data.Settings.Monitor));
        MonitorText = index == 0 ? Lang.T("PrimaryMonitor") : Lang.T("MonitorNumber", index + 1);
        var offset = _data.Settings.HorizontalOffset;
        OffsetText = offset == 0 ? Lang.T("Centered") : Lang.T(offset < 0 ? "OffsetLeft" : "OffsetRight", Math.Abs(offset));
    }

    [RelayCommand]
    private void NextMonitor()
    {
        var screens = Native.Screens();
        if (screens.Count == 0) return;
        var index = Math.Max(0, screens.FindIndex(s => s.Device == _data.Settings.Monitor));
        var next = screens[(index + 1) % screens.Count];
        _data.Settings.Monitor = next.IsPrimary ? null : next.Device;
        SavePlacement();
    }

    [RelayCommand] private void MoveLeft() => Move(-OffsetStep);
    [RelayCommand] private void MoveRight() => Move(OffsetStep);

    /// <summary>Đưa thẳng về mép trái, chính giữa hoặc mép phải; MoveTo tự cắt về đúng mép màn hình.</summary>
    [RelayCommand] private void SnapLeft() => Snap(int.MinValue);
    [RelayCommand] private void SnapCenter() => Snap(0);
    [RelayCommand] private void SnapRight() => Snap(int.MaxValue);

    private void Snap(int offset)
    {
        MoveTo(offset);
        SavePlacement();
    }

    private void Move(int by)
    {
        MoveTo(_data.Settings.HorizontalOffset + by);
        SavePlacement();
    }

    /// <summary>Dời viên thuốc nhưng chưa lưu, để gọi liên tục trong lúc kéo chuột.</summary>
    public void MoveTo(double offset)
    {
        // Giới hạn theo màn hình thật để không phải bấm bù khi đã chạm mép.
        var screen = IslandWindow.TargetScreen(_data.Settings);
        var limit = screen is null ? 0 : (int)ScreenLayout.MaxOffset(screen.Work, screen.Scale, IslandWindow.MinPillWidth);
        _data.Settings.HorizontalOffset = (int)Math.Clamp(offset, -limit, limit);
        PlacementChanged?.Invoke();
    }

    public void SavePlacement()
    {
        _data.SaveSettings();
        Refresh();
        PlacementChanged?.Invoke();
    }

    /// <summary>Đăng ký phím tắt đang lưu, gọi lúc khởi động và sau khi ô nhập phím mất focus.</summary>
    public void ApplyHotkey()
    {
        var settings = _data.Settings;
        var ok = TryRegisterHotkey?.Invoke(settings.HotkeyModifiers, settings.HotkeyKey) ?? true;
        HotkeyError = ok ? "" : Lang.T("HotkeyTaken", HotkeyText);
    }

    public void SetHotkey(uint modifiers, uint key)
    {
        if (TryRegisterHotkey?.Invoke(modifiers, key) == false)
        {
            HotkeyError = Lang.T("HotkeyTaken", HotkeyService.Describe(modifiers, key));
            return;
        }
        _data.Settings.HotkeyModifiers = modifiers;
        _data.Settings.HotkeyKey = key;
        _data.SaveSettings();
        HotkeyText = HotkeyService.Describe(modifiers, key);
        HotkeyError = "";
    }

    public string UpdateHint => Lang.T(Packaged.IsStore ? "StoreHint" : "UpdateHint");

    /// <summary>Tìm xong: giao diện hiện menu với bản mới (nếu có) và các dòng thông báo.</summary>
    public event Action<AppRelease?, IReadOnlyList<string>>? UpdateChecked;

    public string UpdateFolder
    {
        get => _data.Settings.UpdateFolder;
        set { _data.Settings.UpdateFolder = value; _data.SaveSettings(); }
    }

    /// <summary>Xem USB và thư mục trước vì không cần mạng; không có bản mới thì mới hỏi GitHub.</summary>
    [RelayCommand(CanExecute = nameof(CanUpdate))]
    private async Task UpdateAsync()
    {
        if (Packaged.IsStore)
        {
            try { UpdateService.OpenStore(); }
            catch (Win32Exception) { UpdateMessage = Lang.T("UpdateFailed"); }
            return;
        }

        UpdateMessage = Lang.T("Checking");
        AppRelease? release = null;
        var notes = new List<string> { Lang.T("CurrentVersion", Version) };
        try { release = await Task.Run(() => UpdateService.FindInFolders(UpdateFolder)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { notes.Add(e.Message); }

        if (release is null)
        {
            try
            {
                release = await UpdateService.FindOnGitHubAsync();
                if (release is null) notes.Add(Lang.T("NoNewer"));
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or InvalidDataException) { notes.Add(Lang.T("NoGitHub")); }
        }
        if (release is not null) notes.Add(Lang.T("NewVersion", release.Version, release.IsFile ? Path.GetDirectoryName(release.Location)! : "GitHub"));

        UpdateMessage = "";
        UpdateChecked?.Invoke(release, notes);
    }

    [RelayCommand]
    private async Task InstallUpdateAsync(AppRelease release)
    {
        try
        {
            UpdateMessage = Lang.T("Downloading", 0);
            await UpdateService.InstallAsync(release, new Progress<int>(percent => UpdateMessage = Lang.T("Downloading", percent)));
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or InvalidDataException or UnauthorizedAccessException or Win32Exception)
        {
            await Task.Yield(); // để các báo cáo phần trăm còn trong hàng đợi hiện xong trước
            UpdateMessage = Lang.T("UpdateFailed");
        }
    }

    private bool CanUpdate() => !InstallUpdateCommand.IsRunning;

    [RelayCommand] private void Hide() => HideRequested?.Invoke();
    [RelayCommand] private void Quit() => QuitRequested?.Invoke();
}
