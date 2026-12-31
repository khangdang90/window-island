using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

public sealed record FileRow(string Path)
{
    public string Name => System.IO.Path.GetFileName(Path.TrimEnd('\\')) is { Length: > 0 } name ? name : Path;
    public string Icon => System.IO.Path.HasExtension(Path) ? "\uE8A5" : "\uE8B7";
}

public sealed record ClipRow(string Text)
{
    /// <summary>Gộp xuống dòng và khoảng trắng để xem trước trên một dòng.</summary>
    public string Preview { get; } =
        string.Join(' ', Text[..Math.Min(Text.Length, 300)].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

public sealed partial class ShelfViewModel : ObservableObject
{
    private readonly AppData _data;
    private readonly ClipboardHistory _history = new();

    public ObservableCollection<FileRow> Files { get; } = [];
    public ObservableCollection<ClipRow> Clips { get; } = [];
    [ObservableProperty] public partial bool HasFiles { get; private set; }
    [ObservableProperty] public partial bool HasClips { get; private set; }
    [ObservableProperty] public partial bool ClipboardEnabled { get; private set; }
    [ObservableProperty] public partial string Message { get; private set; } = "";

    public ShelfViewModel(AppData data)
    {
        _data = data;
        ClipboardEnabled = data.Settings.ClipboardEnabled;
        ShowFiles();
    }

    public void RefreshText() => Message = "";

    public void AddFiles(IEnumerable<string> paths)
    {
        _data.Tray.Add(paths);
        SaveFiles();
    }

    [RelayCommand] private void RemoveFile(FileRow row) { _data.Tray.Remove(row.Path); SaveFiles(); }
    [RelayCommand] private void ClearFiles() { _data.Tray.Clear(); SaveFiles(); }

    [RelayCommand]
    private void OpenFile(FileRow row)
    {
        Message = "";
        try { Process.Start(new ProcessStartInfo(row.Path) { UseShellExecute = true })?.Dispose(); }
        catch (Exception e) when (e is Win32Exception or FileNotFoundException)
        {
            Message = Lang.T("OpenFileFailed", row.Name);
        }
    }

    private void SaveFiles()
    {
        Message = "";
        _data.SaveTray();
        ShowFiles();
    }

    private void ShowFiles()
    {
        Files.Clear();
        foreach (var path in _data.Tray.Paths) Files.Add(new FileRow(path));
        HasFiles = Files.Count > 0;
    }

    public void AddClip(string text) { if (_history.Add(text)) ShowClips(); }

    [RelayCommand]
    private void CopyClip(ClipRow row) =>
        Message = Lang.T(ClipboardService.TryCopy(row.Text) ? "Copied" : "ClipboardBusy");

    [RelayCommand] private void RemoveClip(ClipRow row) { _history.Remove(row.Text); ShowClips(); }
    [RelayCommand] private void ClearClips() { _history.Clear(); ShowClips(); }

    public void SetClipboardEnabled(bool enabled)
    {
        ClipboardEnabled = enabled;
        if (!enabled) ClearClips();
    }

    private void ShowClips()
    {
        Clips.Clear();
        foreach (var text in _history.Items) Clips.Add(new ClipRow(text));
        HasClips = Clips.Count > 0;
    }
}
