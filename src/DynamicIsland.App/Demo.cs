using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIsland.App.Services;
using DynamicIsland.App.ViewModels;

namespace DynamicIsland.App;

/// <summary>
/// Chế độ "--demo &lt;trạng thái&gt;": mở island với dữ liệu mẫu trong thư mục tạm để chụp ảnh giao diện.
/// Thêm ngôn ngữ (vi, en) và tên file PNG nếu muốn lưu ảnh rồi thoát. Trạng thái: collapsed, no-music, peek, alert hoặc tên một tab (media, notes, clock, alarms, stats, shelf, settings), usage là tab stats đang mở nhật ký data.
/// </summary>
internal static class Demo
{
    public static AppData CreateData(string state, bool english)
    {
        var folder = Directory.CreateTempSubdirectory("dynamic-island-demo-").FullName;
        var data = new AppData(folder);
        var now = DateTime.UtcNow;
        data.Notes.Add(now.AddDays(-1)).Text = english ? "Shopping in port\n- AA batteries\n- Data SIM" : "Mua đồ khi cập cảng\n- Pin AA\n- Sim dữ liệu";
        data.Notes.Add(now.AddHours(-3)).Text = english ? "Watch handover\nCheck the forward mooring lines again." : "Giao ca\nKiểm tra lại dây buộc tàu phía mũi.";
        data.Notes.Add(now).Text = english
            ? "Today\n\n1. Safety meeting 08:00\n2. Inspect cargo hold no. 3\n3. Update the ballast plan"
            : "Việc trong ngày\n\n1. Họp an toàn 08:00\n2. Kiểm tra hầm hàng số 3\n3. Cập nhật kế hoạch dằn (ballast plan)";
        data.Alarms.AddTimer(TimeSpan.FromMinutes(12.4), english ? "Tea" : "Pha trà", now);
        data.Alarms.AddReminder(now.AddDays(1), english ? "Send noon report" : "Gửi báo cáo noon report");
        if (state == "alert") data.Alarms.AddReminder(now, english ? "Safety meeting before cargo work" : "Họp an toàn trước khi làm hàng");
        data.Tray.Add([@"C:\Demo\Stowage plan.pdf", @"C:\Demo\Checklist.xlsx", english ? @"C:\Demo\Hold photos" : @"C:\Demo\Ảnh hầm hàng"]);
        var today = DateOnly.FromDateTime(DateTime.Now);
        for (var i = 0; i < 12; i++) data.Usage.Add(today.AddDays(-i), 1_310_000_000L * (i * 7 % 5 + 1) / 2, 96_000_000L * (i * 3 % 7 + 1));
        data.Settings.ShowMusic = state != "no-music";
        data.Settings.ShipOffsetMinutes = 8 * 60 + 30;
        return data;
    }

    public static void Fill(MainViewModel vm, bool english)
    {
        vm.Media.Show(new MediaState(english ? "Ocean sample song" : "Bài hát mẫu trên đại dương", english ? "Sample artist" : "Nghệ sĩ mẫu", "Demo", Cover(),
            true, true, true, false, TimeSpan.FromSeconds(83), TimeSpan.FromSeconds(214), 1, DateTimeOffset.Now));
        vm.Stats.Show(new SystemStats(23, 61, 9.7, 15.9, 1_340_000, 86_000, Hardware: new(17, 62, 48)));
        vm.Stats.Show(new Battery(78, true));
        vm.Stats.ShowPowerMode();
        vm.Shelf.AddClip("ETA pilot station 0600 LT");
        vm.Shelf.AddClip(english ? "Longer text is shown\non a single line so it stays readable" : "Đoạn văn bản dài hơn\nđược gộp lại thành một dòng để dễ nhìn");
    }

    public static void Show(MainViewModel vm, IslandWindow window, string state)
    {
        if (state == "peek") vm.State.SetHover(true);
        else if (state == "usage") { window.Open("stats"); vm.Stats.ToggleLogCommand.Execute(null); }
        else if (vm.Tabs.Any(t => t.Key == state)) window.Open(state);
    }

    /// <summary>Lưu island thành ảnh PNG nền trong suốt, nét gấp 3, để làm ảnh giới thiệu.</summary>
    public static void SavePicture(IslandWindow window, string path, Action done)
    {
        const double scale = 3;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; // chờ hiệu ứng mở xong
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var image = new RenderTargetBitmap((int)(window.ActualWidth * scale), (int)(window.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            image.Render(window);
            var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(image) } };
            using (var file = File.Create(path)) png.Save(file);
            done();
        };
        timer.Start();
    }

    private static ImageSource Cover()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new LinearGradientBrush(Color.FromRgb(255, 159, 10), Color.FromRgb(20, 60, 140), 90), null, new Rect(0, 0, 320, 320));
            context.DrawEllipse(Brushes.White, null, new Point(160, 130), 44, 44);
        }
        var image = new RenderTargetBitmap(320, 320, 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        image.Freeze();
        return image;
    }
}
