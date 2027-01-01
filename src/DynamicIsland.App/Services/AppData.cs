using System.IO;
using DynamicIsland.Core;

namespace DynamicIsland.App.Services;

/// <summary>Toàn bộ dữ liệu lưu trên đĩa của app, trong một thư mục.</summary>
public sealed class AppData
{
    private readonly JsonStore<NoteBook> _notes;
    private readonly JsonStore<AlarmBook> _alarms;
    private readonly JsonStore<FileTray> _tray;
    private readonly JsonStore<AppSettings> _settings;
    private readonly JsonStore<DataUsage> _usage;

    public NoteBook Notes { get; }
    public AlarmBook Alarms { get; }
    public FileTray Tray { get; }
    public AppSettings Settings { get; }
    public DataUsage Usage { get; }

    /// <summary>Lỗi của lần lưu gần nhất, null nếu lưu được.</summary>
    public string? SaveError { get; private set; }
    public event Action? SaveErrorChanged;

    public AppData(string folder)
    {
        _notes = new(Path.Combine(folder, "notes.json"));
        _alarms = new(Path.Combine(folder, "alarms.json"));
        _tray = new(Path.Combine(folder, "tray.json"));
        _settings = new(Path.Combine(folder, "settings.json"));
        _usage = new(Path.Combine(folder, "usage.json"));
        Notes = _notes.Load();
        Alarms = _alarms.Load();
        Tray = _tray.Load();
        Settings = _settings.Load();
        Usage = _usage.Load();
    }

    public bool SaveNotes() => Try(() => _notes.Save(Notes));
    public bool SaveAlarms() => Try(() => _alarms.Save(Alarms));
    public bool SaveTray() => Try(() => _tray.Save(Tray));
    public bool SaveSettings() => Try(() => _settings.Save(Settings));
    public bool SaveUsage() => Try(() => _usage.Save(Usage));

    private bool Try(Action save)
    {
        string? error = null;
        try { save(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error = e.Message;
        }
        if (error != SaveError)
        {
            SaveError = error;
            SaveErrorChanged?.Invoke();
        }
        return error is null;
    }
}
