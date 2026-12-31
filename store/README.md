# Đưa app lên Microsoft Store

Gói để nộp là `WindowIsland-Store.msix` (mục Artifacts của lần build, hoặc tự tạo bằng `store/build-msix.ps1` sau khi `dotnet publish`). Gói không ký sẵn, vì Store tự ký sau khi duyệt; do đó nó **không cài trực tiếp được**, muốn chép qua USB thì dùng `WindowIsland-Setup.exe`.

## Làm một lần

1. Đăng ký tài khoản **cá nhân** tại <https://developer.microsoft.com/en-us/store/register>.
2. Trong Partner Center, tạo app mới loại **MSIX** và giữ tên app.
3. Mở mục **Product identity** của app, chép ba giá trị vào `store/identity.json`:

| Partner Center | identity.json |
|---|---|
| Package/Identity/Name | `name` |
| Package/Identity/Publisher | `publisher` |
| Package/Properties/PublisherDisplayName | `publisherDisplayName` |

   Tên đã giữ ghi vào `displayName`. Ba giá trị này phải khớp từng ký tự, nếu không Store từ chối gói.
4. Build lại để có gói mang đúng thông tin của bạn.

## Mỗi lần nộp

1. Tải `WindowIsland-Store.msix` lên mục Packages.
2. Điền trang giới thiệu theo [listing.md](listing.md), ảnh trong `images/`.
3. Link chính sách riêng tư: trang `PRIVACY.md` của repo (repo phải công khai).
4. Phần giải thích **runFullTrust** và **globalMediaControl**: chép đoạn "Restricted capabilities" trong listing.md.

## Bản Store khác bản thường ở đâu

- Nút **Cập nhật** mở Microsoft Store.
- Dữ liệu nằm trong thư mục riêng của gói. Lần chạy đầu tự chép ghi chú từ bản thường sang.
- **Gỡ bản Store là mất luôn ghi chú**, vì Windows xóa thư mục riêng đó. Bản thường thì giữ lại.
- Không nên cài cả hai bản cùng lúc: chỉ một bản chạy được một lúc.
