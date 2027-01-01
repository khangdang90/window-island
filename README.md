# Window Island 1.10.0

Viên thuốc nhỏ ở cạnh trên màn hình cho Windows 10/11: nhạc, ghi chú, đồng hồ LT/UTC/giờ tàu, hẹn giờ, thông số máy, khay file. Tác giả: KHANG DANG. ([English](README.en.md))

![Xem nhanh](docs/images/vi-peek.png)

![Đồng hồ và lịch](docs/images/vi-clock.png)

## Chạy

Tải `WindowIsland-Setup-1.10.0.exe` ở trang **[Releases](../../releases/latest)** rồi mở. Chạy được trên Windows 10 (từ 1809) và Windows 11 bản 64-bit, không cần quyền admin, không cần cài thêm gì: .NET đã nằm sẵn trong bộ cài.

Bộ cài chưa ký số nên Windows có thể hiện "Windows protected your PC": bấm **More info → Run anyway**.

Thoát: chuột phải vào icon ở khay hệ thống, chọn **Thoát**.

## Dùng

| Muốn | Làm |
|---|---|
| Xem nhanh bài hát, giờ, pin, việc sắp tới | Rê chuột vào viên thuốc |
| Mở đầy đủ | Bấm vào viên thuốc, hoặc `Ctrl + Alt + Space` (đổi được trong Cài đặt) |
| Thu gọn | `Esc` hoặc bấm ra ngoài |
| Chuyển tab | `Ctrl + 1` … `Ctrl + 7` |
| Giữ tạm file | Kéo file thả vào viên thuốc. Chỉ nhớ đường dẫn, không đụng tới file gốc |
| Lấy lại đoạn đã copy | Tab **Khay file và clipboard**, bấm vào đoạn đó. 20 đoạn gần nhất, chỉ nằm trong RAM |
| Bật / tắt tốc độ mạng, nhạc, nhớ clipboard | Tab **Cài đặt** |
| Xem data đã dùng hôm nay và các ngày trước | Tab **Thông số máy**, ô **Mạng**, bấm **Nhật ký** |
| Đổi ngôn ngữ | Tab **Cài đặt**, bấm `Tiếng Việt` / `English` |
| Tự chạy khi bật máy | Tab **Cài đặt**, bật **Khởi động cùng Windows** |
| Dời sang trái / phải, vào sát góc | Giữ chuột trái vào viên thuốc rồi kéo, hoặc tab **Cài đặt**, **Vị trí ngang** |
| Đổi màn hình | Tab **Cài đặt**, **Hiện trên** |
| Ẩn tạm | Chuột phải vào icon ở khay hệ thống, chọn **Ẩn island** |

Tốc độ mạng tính bằng byte: 1 MB/s = 8 Mbps của gói cước. Island tự ẩn khi có app toàn màn hình, nhưng vẫn hiện khi đến giờ nhắc.

## Cập nhật

Mở tab **Cài đặt**, bấm **Cập nhật**. App tìm bản mới hơn theo thứ tự:

1. File `WindowIsland-Setup-….exe` nằm ngay trong ổ USB đang cắm (không nằm trong thư mục con), hoặc trong thư mục cập nhật chọn ở menu của nút này. Dùng được thư mục trên máy hoặc thư mục Google Drive đã đồng bộ. Có nhiều bản thì app lấy bản mới nhất. Không cần mạng.
2. GitHub Releases.

Chọn **Cập nhật và mở lại**: app đối chiếu mã SHA-256, tự cài, tự mở lại; ghi chú và cài đặt giữ nguyên. App chỉ nối mạng khi bạn bấm nút này.

## Dữ liệu

Nằm trong `%LOCALAPPDATA%\DynamicIsland`: `notes.json` (ghi chú), `alarms.json` (hẹn giờ, nhắc việc), `tray.json` (khay file), `settings.json` (cài đặt), `usage.json` (lượng data theo ngày).

Chuyển sang máy khác: cài app, thoát app ở cả hai máy, rồi copy các file trên sang. Gỡ app không xóa thư mục này.

Xem thêm: [Chính sách riêng tư](PRIVACY.md).

## Giới hạn

- Chỉ hiện nhạc của những app có báo cho Windows biết đang phát gì.
- Island nằm đè lên cạnh trên nên có thể che một phần app đang phóng to; kéo nó sang trái / phải để tránh.
- Đã thử tự động trên Windows Server 2025 và 2022. Windows 10 bản thường: chưa kiểm chứng.

## Build lại

```powershell
dotnet publish src/DynamicIsland.App -c Release -r win-x64 --self-contained -p:DebugType=none -o publish
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" installer\setup.iss
```

Cách đọc code, chạy test và phát hành: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md). Đưa lên Microsoft Store: [store/README.md](store/README.md).

## Giấy phép

MIT, xem file [LICENSE](LICENSE). Thư viện đi kèm: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

Dự án độc lập, không liên quan tới Apple. "Dynamic Island" và "iPhone" là nhãn hiệu của Apple Inc.
