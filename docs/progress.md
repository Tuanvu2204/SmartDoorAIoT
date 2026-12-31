# Tiến độ triển khai – SMART DOOR AIoT

## Đã hoàn thành
- Giữ nguyên cấu trúc `SmartDoorAIoT.slnx` và `SmartDoor.Web` (.NET 10).
- Cài đặt EF Core 10.0.9 (SqlServer, Sqlite, Design, Tools).
- Đầy đủ 11 bảng nghiệp vụ + `SystemSettings` trong `ApplicationDbContext`.
- `SeedData` tạo 2 cửa (`Cửa chính`, `Phòng thiết bị`), thiết bị mô phỏng `SIM-DOOR-01`, thẻ `A1B2C301` (Minh Anh), `A1B2C308` (bị khóa), tài khoản `Lan Hương` (bị khóa).
- `AccessService`, `AlertService`, `DeviceService`, `DeviceMonitorService`, `SmartDoorHub`.
- 10 trang MVC đầy đủ bằng tiếng Việt, giao diện offline không cần Internet.
- API mô phỏng (`/api/simulator/scan`) và API IoT (`/api/access/request`, `/api/iot/*`, `/api/analytics/summary`, `/api/ai/recognize`).
- Script `CHAY_WEB.cmd`, `README.md`, `docs/api.md`, `docs/erd.md`, `docs/test-cases.md`.

## Còn lại / Cần kiểm tra thêm trên máy thật
- Kiểm tra SQL Server LocalDB trực tiếp (môi trường sandbox chặn truy cập registry LocalDB).
- Tạo migration EF Core chính thức cho SQL Server và sinh `Database/script.sql` khi chạy trên máy có quyền đầy đủ.
- Kết nối ESP32-S3 thật với `X-Device-Key` sau khi xong giai đoạn Demo.

