# Dành cho người đọc và sửa code

## Đọc code bắt đầu từ đâu

Tên ban đầu của app là "Dynamic Island", nên code, file `.exe` và thư mục dữ liệu vẫn mang tên `DynamicIsland`: đổi thì bản đã cài sẽ không nâng cấp được.

```
src/DynamicIsland.Core/   Logic thuần C#, không dính tới giao diện → có test
src/DynamicIsland.App/    Giao diện WPF
  App.xaml.cs             Điểm bắt đầu: chỉ cho chạy một bản, tạo cửa sổ và icon khay
  IslandWindow.xaml(.cs)  Viên thuốc: co giãn, rê chuột, kéo thả, vị trí
  Views/                  Giao diện từng tab (XAML)
  ViewModels/             Dữ liệu và lệnh cho từng tab
  Services/               Phần nói chuyện với Windows: nhạc, clipboard, phím tắt...
tests/                    Test cho Core
installer/                Bộ cài (Inno Setup) và script cài thử
store/                    Gói Microsoft Store (MSIX) và hướng dẫn nộp
```

Thứ tự nên đọc: `IslandState.cs` (quy tắc chuyển trạng thái) → `NotesViewModel.cs` + `NotesView.xaml` (một tab trọn vẹn) → `IslandWindow.xaml.cs`.

Mẫu dùng xuyên suốt là **MVVM**: View (XAML) chỉ vẽ, ViewModel giữ dữ liệu, hai bên nối bằng `{Binding ...}`. `[ObservableProperty]` làm giao diện tự cập nhật khi giá trị đổi; `[RelayCommand]` biến một hàm thành lệnh để nút bấm gọi.

## Tự build

Cần Windows 10/11 và [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet test tests/DynamicIsland.Core.Tests        # chạy test
dotnet run --project src/DynamicIsland.App         # chạy app
dotnet run --project src/DynamicIsland.App -- --demo notes   # xem giao diện với dữ liệu mẫu (thêm "en" ở cuối để xem tiếng Anh)

# Tạo bộ cài (cần Inno Setup 6)
dotnet publish src/DynamicIsland.App -c Release -r win-x64 --self-contained -p:DebugType=none -o publish
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" installer\setup.iss
```

`--demo` nhận: `collapsed`, `no-music`, `peek`, `alert`, `media`, `notes`, `clock`, `alarms`, `stats`, `usage`, `shelf`, `settings`. Đóng bằng Task Manager.

**Phát hành bản mới:** tăng số phiên bản trong `Directory.Build.props` và `installer/setup.iss`, sửa `RELEASE-NOTES.md` và số phiên bản trong hai file README, rồi đưa lên nhánh `main`. GitHub Actions tự kiểm tra và đăng lên trang Releases.

## Cần thử tay trên máy thật

Máy build không có các thứ này nên chưa được kiểm tra tự động:

- [ ] Spotify và YouTube: tên bài, ảnh bìa, nút lùi/phát/tiến
- [ ] Rê chuột, bấm mở, bấm ra ngoài để đóng; gõ tiếng Việt trong ghi chú
- [ ] Đang gõ ở app khác, rê chuột vào island: không bị mất con trỏ
- [ ] Kéo file vào khay và kéo ra thư mục khác; file gốc vẫn còn
- [ ] Hẹn giờ 1 phút: có chuông, bấm Xong và Sau 5 phút
- [ ] Phần trăm pin, cắm/rút sạc
- [ ] Tỉ lệ màn hình 125%, 150%; hai màn hình
- [ ] Tự ẩn khi xem phim hoặc trình chiếu toàn màn hình
- [ ] Khởi động lại máy: app tự chạy
