using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

public sealed partial class NoteRow(Note note, Action changed) : ObservableObject
{
    public Note Note => note;

    public string Text
    {
        get => note.Text;
        set
        {
            if (value == note.Text) return;
            note.Text = value;
            note.UpdatedUtc = DateTime.UtcNow;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Updated));
            changed();
        }
    }

    /// <summary>Dòng đầu tiên có chữ được dùng làm tiêu đề.</summary>
    public string Title
    {
        get
        {
            var line = note.Text.AsSpan().TrimStart();
            var end = line.IndexOfAny('\r', '\n');
            if (end >= 0) line = line[..end];
            return line.Length == 0 ? Lang.T("NewNote") : line[..Math.Min(line.Length, 80)].ToString();
        }
    }

    public string Updated => Texts.When(note.UpdatedUtc.ToLocalTime(), DateTime.Now);
}

public sealed partial class NotesViewModel : ObservableObject
{
    private readonly AppData _data;
    private readonly DispatcherTimer _save = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private readonly DispatcherTimer _undoLimit = new() { Interval = TimeSpan.FromSeconds(10) };
    private (Note Note, int Index)? _deleted;
    private bool _dirty;

    public ObservableCollection<NoteRow> Rows { get; } = [];
    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasSelection))] public partial NoteRow? Selected { get; set; }
    [ObservableProperty] public partial bool CanUndo { get; private set; }
    [ObservableProperty] public partial string EmptyText { get; private set; } = "";
    public bool HasSelection => Selected is not null;

    /// <summary>Yêu cầu giao diện đưa con trỏ vào ô soạn thảo.</summary>
    public event Action? EditRequested;

    public NotesViewModel(AppData data)
    {
        _data = data;
        _save.Tick += (_, _) => Flush();
        _undoLimit.Tick += (_, _) => ForgetDeleted();
        Refresh();
    }

    public void RefreshText() => Refresh();

    partial void OnSearchChanged(string value) => Refresh();

    private void Refresh(Note? select = null)
    {
        select ??= Selected?.Note;
        Rows.Clear();
        foreach (var note in _data.Notes.Search(Search)) Rows.Add(new NoteRow(note, MarkDirty));
        Selected = Rows.FirstOrDefault(r => r.Note == select) ?? Rows.FirstOrDefault();
        EmptyText = Rows.Count > 0 ? "" : Search.Trim().Length > 0 ? Lang.T("NoNotesFound") : Lang.T("NoNotes");
    }

    [RelayCommand]
    private void Add()
    {
        // Đã có sẵn một ghi chú trống thì dùng lại, tránh sinh ra hàng loạt ghi chú rỗng.
        var note = _data.Notes.Notes.FirstOrDefault(n => string.IsNullOrWhiteSpace(n.Text)) ?? _data.Notes.Add(DateTime.UtcNow);
        Search = "";
        Refresh(note);
        MarkDirty();
        EditRequested?.Invoke();
    }

    [RelayCommand]
    private void Delete()
    {
        if (Selected is not { } row) return;
        var position = Rows.IndexOf(row);
        _deleted = (row.Note, _data.Notes.Delete(row.Note));
        Refresh(position + 1 < Rows.Count ? Rows[position + 1].Note : null);
        CanUndo = true;
        _undoLimit.Stop();
        _undoLimit.Start();
        MarkDirty();
    }

    [RelayCommand]
    private void Undo()
    {
        if (_deleted is not { } deleted) return;
        _data.Notes.Restore(deleted.Note, deleted.Index);
        ForgetDeleted();
        Search = "";
        Refresh(deleted.Note);
        MarkDirty();
    }

    private void ForgetDeleted()
    {
        _undoLimit.Stop();
        _deleted = null;
        CanUndo = false;
    }

    private void MarkDirty()
    {
        _dirty = true;
        _save.Stop();
        _save.Interval = TimeSpan.FromMilliseconds(600);
        _save.Start();
    }

    /// <summary>Lưu ngay nếu có thay đổi. Lưu lỗi (đĩa đầy...) thì giữ trạng thái chưa lưu và thử lại sau 5 giây.</summary>
    public void Flush()
    {
        _save.Stop();
        if (!_dirty) return;
        _dirty = !_data.SaveNotes();
        if (!_dirty) return;
        _save.Interval = TimeSpan.FromSeconds(5);
        _save.Start();
    }
}
