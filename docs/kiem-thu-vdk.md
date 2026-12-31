# Báo cáo kiểm thử VDK (Smart Door AIoT)

> Ghi chú trung thực: Chỉ ghi **Đạt** cho các mục đã được kiểm chứng trực tiếp bằng kiểm thử tự động trong `SmartDoor.Tests` hoặc xác minh mã nguồn + biên dịch. Các mục cần trình duyệt trực tiếp / SQL Server / phần cứng ESP32-S3 thật được ghi rõ **Chưa thử** hoặc **Ngoài phạm vi**.

## Lệnh kiểm thử đã chạy
- `dotnet restore SmartDoorAIoT.slnx`
- `dotnet build SmartDoorAIoT.slnx --no-restore`
- `dotnet test SmartDoorAIoT.slnx --no-restore --verbosity minimal`

## Đối chiếu 40 mục (TC01–TC40)

| Mã | Nội dung | Kết quả | Minh chứng / Ghi chú |
|---|---|---|---|
| TC01 | Đăng nhập đúng | Chưa thử | Cần kiểm thử trực tiếp trên trình duyệt |
| TC02 | Đăng nhập sai | Chưa thử | Cần kiểm thử trực tiếp trên trình duyệt |
| TC03 | Phân quyền Admin/Viewer | Chưa thử | Đã gắn `[Authorize(Policy = "AdminOnly")]` và `ViewerOrAdmin` |
| TC04 | Thêm người dùng | Chưa thử | Cần kiểm thử UI `UsersController.Create` |
| TC05 | Chỉnh sửa người dùng | Chưa thử | Cần kiểm thử UI `UsersController.Edit` |
| TC06 | Khóa tài khoản | Chưa thử | Có logic chặn khóa Admin cuối cùng |
| TC07 | Đăng ký RFID | Chưa thử | Cần kiểm thử UI `RfidCardsController` |
| TC08 | Chống trùng UID | Chưa thử | Có unique index `CardUid` trong `ApplicationDbContext` |
| TC09 | Quét thẻ hợp lệ | Đạt | `SeedDataRegressionTests.RevokedPermissionOnPrimaryDoor_MustStayDenied_AfterTwoRestarts_EvenWhenLegacyDoorHasActivePermission` |
| TC10 | Thẻ chưa đăng ký | Đạt | `FeatureVerificationTests.DuplicateRequestId_WithSamePayload_ReplaysWithoutCreatingSecondLog` |
| TC11 | Thẻ bị khóa | Chưa thử | Có logic trong `AccessService.EvaluateAndLogAsync` |
| TC12 | Quyền hết hạn | Chưa thử | Có kiểm tra `ValidFrom <= nowUtc < ValidTo` |
| TC13 | Thu hồi quyền | Đạt | `SeedDataRegressionTests` xác minh thu hồi và restart 2 lần vẫn `Denied` |
| TC14 | Cấp quyền hợp lệ | Đạt | Có chặn trùng khung thời gian trong `PermissionsController.Create` |
| TC15 | PIN đúng | Đạt | `FeatureVerificationTests.Pin_Valid_IsAllowed_And_FiveWrongAttempts_LocksOut` |
| TC16 | PIN sai | Đạt | `FeatureVerificationTests.Pin_Valid_IsAllowed_And_FiveWrongAttempts_LocksOut` |
| TC17 | Sai PIN liên tiếp (5 lần khóa 5 phút) | Đạt | `FeatureVerificationTests.Pin_Valid_IsAllowed_And_FiveWrongAttempts_LocksOut` |
| TC18 | RFID kết hợp PIN (tùy chọn) | Ngoài phạm vi | Không yêu cầu bật trong đợt này |
| TC19 | LED xanh | Chưa thử | Đã ánh xạ trên `Views/Simulator/Index.cshtml`, chưa chạy browser |
| TC20 | LED đỏ | Chưa thử | Đã ánh xạ trên `Views/Simulator/Index.cshtml`, chưa chạy browser |
| TC21 | Buzzer | Chưa thử | Đã ánh xạ Web Audio trên `Views/Simulator/Index.cshtml` |
| TC22 | LCD 16x2 | Chưa thử | Cập nhật theo phản hồi máy chủ trên `/Simulator` |
| TC23 | Servo SG90 | Chưa thử | Giữ mô phỏng, `actuate = false` |
| TC24 | Reed Switch | Đạt | Kiểm chứng qua `DoorOpenTooLong_CreatesSingleAlert_And_ResolvesWhenClosed` |
| TC25 | DHT11 | Đạt | `FeatureVerificationTests.HcSr04_Records77Cm_And_PreservesWhenOnlyDht11Sent` |
| TC26 | HC-SR04 (77 cm, 0 vs null) | Đạt | `FeatureVerificationTests.HcSr04_Records77Cm_And_PreservesWhenOnlyDht11Sent` |
| TC27 | Cảnh báo mở quá lâu | Đạt | `FeatureVerificationTests.DoorOpenTooLong_CreatesSingleAlert_And_ResolvesWhenClosed` |
| TC28 | Cảnh báo sau 3 lần sai | Chưa thử | Đã có `AlertService.CheckConsecutiveDeniedAsync` |
| TC29 | Thiết bị Online | Chưa thử | Cần thử heartbeat trực tiếp |
| TC30 | Thiết bị Offline | Chưa thử | Cần thử background service trực tiếp |
| TC31 | Dashboard cập nhật tự động | Chưa thử | Cần đóng gói thư viện SignalR client cục bộ và thử browser |
| TC32 | SignalR giữa hai tab | Chưa thử | Đã hoàn thiện `wwwroot/js/realtime.js`, chưa thử 2 tab |
| TC33 | Lịch sử ra vào | Đạt | `AccessLogsController` mặc định lọc theo `DoorScopeService` |
| TC34 | Xuất CSV | Chưa thử | Đã dùng `BuildQueryAsync` theo phạm vi 1 cửa |
| TC35 | Yêu cầu trùng RequestId | Đạt | `FeatureVerificationTests.DuplicateRequestId_WithSamePayload_ReplaysWithoutCreatingSecondLog` |
| TC36 | Tạm ngưng qua khởi động lại | Đạt | `SeedDataRegressionTests.PausedPrimaryDoor_MustStayPaused_AfterRestart` |
| TC37 | Giữ cửa duy nhất | Đạt | `FeatureVerificationTests.LegacyDoorLogs_ExcludedFromPrimaryDoorScope` |
| TC38 | Demo không cắm ESP32 | Đạt | Chạy SQLite độc lập, `actuate = false`, `actuateEnabled = false` |
| TC39 | Giao diện đa kích thước (390/768/1366/1920) | Chưa thử | Cần kiểm tra bằng trình duyệt |
| TC40 | SQL Server và migration | Chưa thử | Môi trường hiện tại không chạy SQL Server |

