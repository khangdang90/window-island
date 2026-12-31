using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DynamicIsland.App.Services;
using DynamicIsland.Core;

namespace DynamicIsland.App.ViewModels;

public sealed partial class AlarmRow(Alarm alarm) : ObservableObject
{
    public Alarm Alarm => alarm;
    public string Text => alarm.Text.Length > 0 ? alarm.Text : Lang.T(alarm.Kind == AlarmKind.Timer ? "Timer" : "Reminder");
    public void RefreshText() => OnPropertyChanged(nameof(Text));
    public string Icon => alarm.Kind == AlarmKind.Timer ? "\uE916" : "\uEA8F";
    [ObservableProperty] public partial string TimeLeft { get; private set; } = "";

    public void Tick(DateTime utc) => TimeLeft = alarm.Kind == AlarmKind.Timer
        ? TimeText.Countdown(alarm.DueUtc - utc)
        : Texts.When(alarm.DueUtc.ToLocalTime(), utc.ToLocalTime());
}

public sealed partial class AlarmsViewModel : ObservableObject
{
    private readonly AppData _data;
    private readonly HashSet<Guid> _announced = [];

    public ObservableCollection<AlarmRow> Upcoming { get; } = [];
    [ObservableProperty] public partial bool HasUpcoming { get; private set; }

    // Mục đang reo
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsRinging))] public partial AlarmRow? Ringing { get; private set; }
    [ObservableProperty] public partial string RingingDetail { get; private set; } = "";
    public bool IsRinging => Ringing is not null;

    // Hiện trên viên thuốc và phần xem nhanh
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasCountdown))] public partial string Countdown { get; private set; } = "";
    [ObservableProperty] public partial string NextText { get; private set; } = "";
    public bool HasCountdown => Countdown.Length > 0;

    // Form nhập
    [ObservableProperty] public partial string TimerInput { get; set; } = "";
    [ObservableProperty] public partial string TimerLabel { get; set; } = "";
    [ObservableProperty] public partial string ReminderText { get; set; } = "";
    [ObservableProperty] public partial string ReminderTime { get; set; } = "";
    [ObservableProperty] public partial string ReminderDay { get; private set; } = "";
    [ObservableProperty] public partial string Error { get; private set; } = "";
    private int _dayOffset;

    /// <summary>Có mục mới đến giờ.</summary>
    public event Action? RingStarted;
    /// <summary>Người dùng đã xử lý mục đang reo.</summary>
    public event Action? RingHandled;

    public AlarmsViewModel(AppData data)
    {
        _data = data;
        Rebuild();
    }

    public void RefreshText()
    {
        Error = "";
        foreach (var row in Upcoming) row.RefreshText();
        Ringing?.RefreshText();
        Tick(DateTime.UtcNow);
    }

    public void Tick(DateTime utc)
    {
        ReminderDay = DayText(utc.ToLocalTime());

        var due = _data.Alarms.Due(utc);
        if (due.Count > 0 && Upcoming.Any(r => r.Alarm.DueUtc <= utc)) Rebuild(utc);
        foreach (var row in Upcoming) row.Tick(utc);

        var timer = Upcoming.FirstOrDefault(r => r.Alarm.Kind == AlarmKind.Timer);
        Countdown = timer?.TimeLeft ?? "";
        NextText = Upcoming.FirstOrDefault() is { } next ? $"{next.TimeLeft}  {next.Text}" : "";

        var first = due.FirstOrDefault();
        if (first?.Id != Ringing?.Alarm.Id) Ringing = first is null ? null : new AlarmRow(first);
        if (first is not null)
        {
            var when = Texts.When(first.DueUtc.ToLocalTime(), utc.ToLocalTime());
            var detail = utc - first.DueUtc > TimeSpan.FromMinutes(2) ? Lang.T("Missed", when) : Lang.T("DueNow", when);
            RingingDetail = due.Count > 1 ? Lang.T("MoreDue", detail, due.Count - 1) : detail;
        }

        // Mỗi mục chỉ reo một lần; báo lại sau 5 phút thì được reo tiếp.
        var fresh = false;
        foreach (var alarm in due) fresh |= _announced.Add(alarm.Id);
        if (fresh) RingStarted?.Invoke();
    }

    [RelayCommand]
    private void Finish()
    {
        if (Ringing is null) return;
        _data.Alarms.Remove(Ringing.Alarm);
        Handled(Ringing.Alarm);
    }

    [RelayCommand]
    private void Snooze()
    {
        if (Ringing is null) return;
        _data.Alarms.Snooze(Ringing.Alarm, DateTime.UtcNow);
        Handled(Ringing.Alarm);
    }

    private void Handled(Alarm alarm)
    {
        _announced.Remove(alarm.Id);
        RingHandled?.Invoke();
        Commit();
    }

    [RelayCommand]
    private void StartPreset(string minutes)
    {
        _data.Alarms.AddTimer(TimeSpan.FromMinutes(int.Parse(minutes)), TimerLabel, DateTime.UtcNow);
        TimerLabel = "";
        Commit();
    }

    [RelayCommand]
    private void StartTimer()
    {
        if (!TimeText.TryParseDuration(TimerInput, out var duration))
        {
            Error = Lang.T("BadDuration");
            return;
        }
        _data.Alarms.AddTimer(duration, TimerLabel, DateTime.UtcNow);
        TimerInput = TimerLabel = "";
        Commit();
    }

    [RelayCommand]
    private void AddReminder()
    {
        if (string.IsNullOrWhiteSpace(ReminderText)) { Error = Lang.T("NeedReminderText"); return; }
        if (!TimeText.TryParseClock(ReminderTime, out var time)) { Error = Lang.T("BadClock"); return; }

        var local = DateTime.Today.AddDays(_dayOffset) + time;
        if (TimeZoneInfo.Local.IsInvalidTime(local)) { Error = Lang.T("InvalidLocalTime"); return; }
        var utc = local.ToUniversalTime();
        if (utc <= DateTime.UtcNow) { Error = Lang.T("TimePassed"); return; }

        _data.Alarms.AddReminder(utc, ReminderText);
        ReminderText = ReminderTime = "";
        _dayOffset = 0;
        Commit();
    }

    [RelayCommand] private void NextDay() => MoveDay(1);
    [RelayCommand] private void PreviousDay() => MoveDay(-1);

    private void MoveDay(int days)
    {
        _dayOffset = Math.Clamp(_dayOffset + days, 0, 365);
        ReminderDay = DayText(DateTime.Now);
    }

    private string DayText(DateTime now) => _dayOffset switch
    {
        0 => Lang.T("Today"),
        1 => Lang.T("Tomorrow"),
        _ => Texts.ShortDay(now.Date.AddDays(_dayOffset)),
    };

    [RelayCommand]
    private void Remove(AlarmRow row)
    {
        _data.Alarms.Remove(row.Alarm);
        Commit();
    }

    private void Commit()
    {
        Error = "";
        _data.SaveAlarms();
        Rebuild();
        Tick(DateTime.UtcNow);
    }

    private void Rebuild() => Rebuild(DateTime.UtcNow);

    private void Rebuild(DateTime utc)
    {
        Upcoming.Clear();
        foreach (var alarm in _data.Alarms.Upcoming(utc)) Upcoming.Add(new AlarmRow(alarm));
        HasUpcoming = Upcoming.Count > 0;
    }
}
