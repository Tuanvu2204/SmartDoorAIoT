# Báo cáo kiểm thử VDK (Smart Door AIoT)

> Kết quả phiên nghiệm thu ngày 2026-12-31. Kiểm thử giao diện bằng Chromium/Playwright và SQL Server trên database riêng `VDK_Acceptance_20261231`; không dùng database gốc. Phần cứng ESP32-S3 thật không được kết nối, nên các mục phần cứng chỉ xác nhận mô phỏng.

## Lệnh kiểm thử đã chạy
- `dotnet restore SmartDoorAIoT.slnx`
- `dotnet build SmartDoorAIoT.slnx --no-restore`
- `dotnet test SmartDoorAIoT.slnx --no-restore --verbosity minimal`
- Bộ kiểm thử hiện có 8 bài được giữ nguyên và bổ sung 2 bài; tổng kết quả cuối: **10/10 đạt**.
- Chromium: 10 trang chính được mở ở 390, 768, 1366 và 1920 px (40 lượt); không phát hiện tràn ngang ở document/body. Modal thêm người dùng hiển thị trong khung 390 px.
- Hai tab Dashboard/Simulator xác nhận cập nhật realtime, chống đếm trùng và tự kết nối lại. Khi ngắt mạng chủ động, Console ghi nhận hai thông báo timeout SignalR dự kiến; sau khi nối lại, kết nối và cập nhật tiếp tục bình thường. Không có HTTP lỗi hoặc request tài nguyên bên ngoài trong lượt kiểm tra local-only.
- Database nghiệm thu riêng được tạo bằng migration SQL Server và sử dụng cho kiểm thử UI; ngưỡng Offline được trả về 15 giây sau bài thử.

## Đối chiếu 40 mục (TC01–TC40)

| Mã | Nội dung | Kết quả | Minh chứng / Ghi chú |
|---|---|---|---|
| TC01 | Đăng nhập đúng và đăng xuất | Đạt | Chromium: đăng nhập admin thành công; đăng xuất quay về trang Login. |
| TC02 | Đăng nhập sai | Đạt | Chromium: thông tin sai bị từ chối và hiển thị `.alert-danger`. |
| TC03 | Phân quyền Admin/Viewer | Đạt | Viewer xem được trang người dùng nhưng không có nút quản trị; `/Simulator` chuyển sang AccessDenied. |
| TC04 | Thêm người dùng | Đạt | Tạo người dùng thử trong DB nghiệm thu; dữ liệu thử đã dọn. |
| TC05 | Chỉnh sửa người dùng | Đạt | Sửa tên/thông tin người dùng qua UI; xác nhận thay đổi trên danh sách. |
| TC06 | Khóa tài khoản | Đạt | Khóa/mở khóa người dùng thử qua UI; không đụng tài khoản DB gốc. |
| TC07 | Đăng ký RFID | Đạt | Đăng ký thẻ qua UI; thẻ thử được thu hồi sau kiểm thử. |
| TC08 | Chống trùng UID | Đạt | Đăng ký UID đã có bị từ chối trong giao diện. |
| TC09 | Quét thẻ hợp lệ | Đạt | `/Simulator`: UID hợp lệ được cho phép; Dashboard cập nhật lượt và lịch sử ngay. |
| TC10 | Thẻ chưa đăng ký | Đạt | UID `FFFFFFFF` bị từ chối trong Simulator; LED đỏ/LCD đổi trạng thái. |
| TC11 | Thẻ bị khóa | Đạt | UID khóa `A1B2C308` bị từ chối, giao diện nêu thẻ RFID đang bị khóa. |
| TC12 | Quyền hết hạn | Đạt | Cấp quyền quá hạn cho user thử; PIN bị từ chối. Bổ sung regression test `ExpiredPermission_MustDenyCardAccess`. |
| TC13 | Thu hồi quyền | Đạt | Thu hồi qua UI và xác nhận từ chối; `SeedDataRegressionTests` giữ nguyên kết quả sau restart. |
| TC14 | Cấp quyền hợp lệ | Đạt | Cấp quyền qua UI và xác thực truy cập; test trên user thử. |
| TC15 | PIN đúng | Đạt | Cấp/đổi PIN qua UI; PIN mới xác thực thành công. |
| TC16 | PIN sai | Đạt | PIN cũ sau đổi và PIN sai bị từ chối. |
| TC17 | Sai PIN liên tiếp (5 lần khóa 5 phút) | Đạt | `FeatureVerificationTests.Pin_Valid_IsAllowed_And_FiveWrongAttempts_LocksOut`. |
| TC18 | RFID kết hợp PIN (tùy chọn) | Ngoài phạm vi | Chức năng tùy chọn, không bật trong phạm vi một cửa hiện tại. |
| TC19 | LED xanh | Đạt | Quét thẻ hợp lệ làm LED xanh sáng trong Simulator (`rgb(16, 185, 129)`). |
| TC20 | LED đỏ | Đạt | Thẻ lạ/đang khóa làm LED đỏ sáng (`rgb(239, 68, 68)`). |
| TC21 | Buzzer | Đạt | Web Audio tạo oscillator khi quét; chỉ xác nhận mô phỏng, không đo buzzer vật lý. |
| TC22 | LCD 16x2 | Đạt | LCD Simulator đổi nội dung theo kết quả: `MO KHOA` / `THE KHONG HOP LE`. |
| TC23 | Servo SG90 | Đạt | Trạng thái servo mô phỏng mở/khóa theo quyết định; không gửi lệnh cơ cấu thật (`actuate=false`). |
| TC24 | Reed Switch | Đạt | Mở/đóng qua UI; trạng thái Dashboard đổi realtime. Test cảnh báo mở lâu cũng đạt. |
| TC25 | DHT11 | Đạt | Thay đổi nhiệt độ/độ ẩm trong Simulator được Dashboard nhận realtime. |
| TC26 | HC-SR04 (77 cm, 0 vs null) | Đạt | Thay đổi khoảng cách cập nhật Dashboard; regression test phân biệt `77`, `0` và `null`. |
| TC27 | Cảnh báo mở quá lâu | Đạt | `FeatureVerificationTests.DoorOpenTooLong_CreatesSingleAlert_And_ResolvesWhenClosed`. |
| TC28 | Cảnh báo sau 3 lần sai | Đạt | Bổ sung `ThreeConsecutiveDeniedScans_CreateOneAlert`; 3 lần từ chối tạo đúng một cảnh báo mức High. |
| TC29 | Thiết bị Online | Đạt | Heartbeat ESP32 mô phỏng cập nhật `Online` trên trang thiết bị và Dashboard. |
| TC30 | Thiết bị Offline | Đạt | Dừng heartbeat; background monitor cập nhật `Offline` trên Dashboard. Kết nối lại thành `Online`; ngưỡng được khôi phục 15 giây. |
| TC31 | Dashboard cập nhật tự động | Đạt | Hai tab Dashboard/Simulator: quét RFID và đổi cảm biến cập nhật mà không F5. |
| TC32 | SignalR giữa hai tab | Đạt | Mất mạng thử nghiệm vào trạng thái Reconnecting; nối lại thành công và nhận sự kiện tiếp. RequestId lặp chỉ tăng lượt một lần. |
| TC33 | Lịch sử ra vào | Đạt | Trang Access Logs hiển thị 15 dòng dữ liệu trong DB nghiệm thu. |
| TC34 | Xuất CSV | Đạt | Export trả HTTP 200, `text/csv`, file không rỗng (3310 byte). |
| TC35 | Yêu cầu trùng RequestId | Đạt | UI replay cùng RequestId trả lại log cũ, tổng lượt chỉ tăng 1; unit test xác nhận chỉ tạo một log. |
| TC36 | Tạm ngưng qua khởi động lại | Đạt | `SeedDataRegressionTests.PausedPrimaryDoor_MustStayPaused_AfterRestart`. |
| TC37 | Giữ cửa duy nhất | Đạt | `FeatureVerificationTests.LegacyDoorLogs_ExcludedFromPrimaryDoorScope`; không tạo cửa/phòng mới. |
| TC38 | Demo không cắm ESP32 | Đạt | Simulator chạy độc lập với phần cứng; API xác nhận `actuate=false`. Chưa thử trên bo mạch thật. |
| TC39 | Giao diện đa kích thước (390/768/1366/1920) | Đạt | 10 trang × 4 kích thước, không tràn document/body; modal user kiểm tra ở 390 px. Ảnh bên dưới. |
| TC40 | SQL Server và migration | Đạt | Migration áp dụng trên DB riêng `VDK_Acceptance_20261231`; không sử dụng/xóa dữ liệu gốc. |

## Ảnh chụp giao diện

![Trang đăng nhập](evidence/login.png)

![Dashboard 390 px](evidence/dashboard-390.png)
![Dashboard 768 px](evidence/dashboard-768.png)
![Dashboard 1366 px](evidence/dashboard-1366.png)
![Dashboard 1920 px](evidence/dashboard-1920.png)

![Simulator 390 px](evidence/simulator-390.png)
![Simulator 768 px](evidence/simulator-768.png)
![Simulator 1366 px](evidence/simulator-1366.png)
![Simulator 1920 px](evidence/simulator-1920.png)

![Modal thêm người dùng tại 390 px](evidence/user-modal-390.png)

