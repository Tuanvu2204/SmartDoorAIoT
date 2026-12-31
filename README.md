# VDK – Hệ thống quản lý và giám sát cửa thông minh ứng dụng IoT

Website quản trị **VDK** (ASP.NET Core MVC .NET 10), hoạt động đầy đủ trên Windows ngay cả khi **đã rút ESP32-S3**.

## Đội ngũ phát triển VDK
1. Nguyễn Huỳnh Tuấn Vũ
2. Huỳnh Lê Trung Kiên
3. Nguyễn Chí Bảo
4. Phan Tiểu Vy
5. Phan Nguyễn Hoàng Duy

## 1. Cấu trúc thư mục
- `SmartDoorAIoT.slnx` – Solution mở bằng Visual Studio
- `SmartDoor.Web/` – Ứng dụng ASP.NET Core MVC + Web API + SignalR + EF Core
- `SmartDoor.Tests/` – Kiểm thử tự động (tùy chọn bổ sung)
- `docs/` – Tài liệu API, ERD, ca kiểm thử và tiến độ
- `CHAY_WEB.cmd` – Script khởi chạy nhanh chế độ Demo trên Windows

## 2. Chạy nhanh chế độ Demo (không cần SQL Server, không cần ESP32)
Cách 1: Nháy đúp tệp `CHAY_WEB.cmd`.

Cách 2: Chạy bằng PowerShell từ thư mục gốc `D:\SmartDoor.Web\SmartDoorAIoT`:
```powershell
dotnet run --project SmartDoor.Web/SmartDoor.Web.csproj --launch-profile Demo
```
Mở trình duyệt tại: **http://127.0.0.1:5081**

> Lần chạy đầu tiên, nhấn **“Tạo tài khoản quản trị lần đầu”** (chỉ khả dụng trên localhost khi chưa có Admin). Sau khi tạo xong, biểu mẫu sẽ tự khóa.

## 3. Cấu hình SQL Server / LocalDB
Mặc định trong `appsettings.json`, `DatabaseProvider` là `SqlServer` và chuỗi kết nối `ConnectionStrings:SmartDoor` dùng LocalDB `(localdb)\MSSQLLocalDB`.

Có thể ghi đè bằng biến môi trường `ConnectionStrings__SmartDoor` hoặc `dotnet user-secrets`:
```powershell
dotnet user-secrets set "ConnectionStrings:SmartDoor" "Server=localhost;Database=SmartDoorAIoT;Trusted_Connection=True;TrustServerCertificate=True" --project SmartDoor.Web
```
Sau đó chạy với profile `SqlServer`:
```powershell
dotnet run --project SmartDoor.Web/SmartDoor.Web.csproj --launch-profile SqlServer
```

## 4. Kịch bản trình diễn trong 3 phút
1. Đăng nhập tài khoản Admin tại `http://127.0.0.1:5081`.
2. Trên **Bảng điều khiển**, bấm **“Thử quét thẻ”**.
3. Chọn **Cửa chính**, giữ thẻ `A1B2C301` (Minh Anh) → bấm **Quét thẻ** → Kết quả: **Được phép** (Mô phỏng).
4. Vào mục **Phân quyền**, bấm **Thu hồi** quyền của **Minh Anh** tại **Cửa chính**.
5. Quay lại **Bảng điều khiển**, bấm **“Thử quét thẻ”** với cùng thẻ `A1B2C301` tại **Cửa chính** → Kết quả: **Bị từ chối** (Quyền truy cập đã bị thu hồi).
6. Dashboard hiển thị: **Tổng 2 lượt | 1 Được phép | 1 Bị từ chối**.
7. Thử thêm: thẻ `A1B2C308` (bị khóa), thẻ `FFFFFFFF` (chưa đăng ký), quét sai cửa (**Phòng thiết bị**), hoặc vào **Thiết bị** → bấm **Bắt đầu mô phỏng**.

## 5. Phạm vi đã hoàn thành vs. phần cần phần cứng về sau
- **Đã chạy thật (không cần phần cứng):** Đăng nhập/Setup Admin lần đầu, 10 trang quản trị đầy đủ, EF Core (SQLite Demo / SQL Server sẵn sàng), trình mô phỏng quét thẻ & thiết bị, lưu lịch sử, cảnh báo từ chối liên tiếp / Offline, xuất CSV UTF-8, phân quyền Admin/Viewer.
- **Chờ phần cứng ESP32-S3:** Gửi dữ liệu thật qua `/api/access/request`, `/api/iot/device/heartbeat`, `/api/iot/sensor-data`, `/api/iot/door/status` với header khóa thiết bị `X-Device-Key`.
- **Giai đoạn AI sau:** `/api/ai/recognize` hiện trả HTTP `501 Not Implemented` theo đúng thiết kế.

