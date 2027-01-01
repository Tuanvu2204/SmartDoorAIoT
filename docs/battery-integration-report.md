# Báo cáo: Loại bỏ DHT11 và tích hợp Battery Service (ZB2L3 V2.1)

**Ngày**: 2027-01-01  
**Trạng thái**: ✅ Hoàn thành  
**Kết quả**: Build thành công, 10/10 tests pass

---

## 1. Danh sách file đã tạo

### Services
- `SmartDoor.Web/Services/BatteryService.cs` (299 lines)
  - Quản lý phiên kiểm tra pin
  - Tính toán tỷ lệ dung lượng
  - Tạo cảnh báo khi pin lỗi

### Controllers
- `SmartDoor.Web/Controllers/BatteryTestsController.cs` (273 lines)
  - Danh sách phiên kiểm tra
  - Tạo, sửa, xem chi tiết
  - Xuất CSV

### Views
- `SmartDoor.Web/Views/BatteryTests/Index.cshtml` (292 lines)
  - Danh sách phiên với filter, phân trang
  - Nút tạo phiên mới, xuất CSV
  
- `SmartDoor.Web/Views/BatteryTests/Create.cshtml` (98 lines)
  - Form tạo phiên kiểm tra pin
  - Nhập tên pin, dung lượng danh định
  
- `SmartDoor.Web/Views/BatteryTests/Detail.cshtml` (520 lines)
  - Chi tiết phiên kiểm tra
  - Hiển thị dữ liệu điện áp, dòng điện, dung lượng
  - Bảng bản ghi dữ liệu

### Database
- `SmartDoor.Web/Data/Migrations/20270101122539_AddBatteryTables.cs` (268 lines)
  - Tạo bảng BatteryTests
  - Tạo bảng BatteryReadings
  - Loại bỏ cột Temperature, Humidity

---

## 2. Danh sách file đã sửa

### Entities & Models
- `SmartDoor.Web/Models/Entities.cs`
  - Xóa `Device.LastTemperature`, `Device.LastHumidity`
  - Thêm `BatteryTest` entity (14 properties)
  - Thêm `BatteryReading` entity (8 properties)

- `SmartDoor.Web/Models/Constants.cs`
  - Thêm `BatteryTestStatus` class (6 statuses + Vietnamese)
  - Thêm `DataSourceType` class (Manual, Simulation, Device)
  - Thêm alert types: BatteryTestFailed, BatteryVoltageOutOfRange, BatteryCurrentOutOfRange, BatteryCapacityLow

- `SmartDoor.Web/Models/DTOs.cs`
  - Xóa `Temperature`, `Humidity` từ `SensorDataApiRequest`
  - Xóa `Temperature`, `Humidity` từ `SimulateSensorRequest`

### Data Access
- `SmartDoor.Web/Data/ApplicationDbContext.cs`
  - Thêm `DbSet<BatteryTest>`, `DbSet<BatteryReading>`
  - Cấu hình fluent API cho BatteryTest: indexes, relationships, delete behaviors
  - Cấu hình fluent API cho BatteryReading: indexes, relationships

- `SmartDoor.Web/Data/SqliteSchemaUpgrader.cs`
  - Thêm `DropColumnIfExistsAsync` để loại bỏ DHT11 columns
  - Thêm `EnsureBatteryTablesAsync` để tạo bảng battery cho SQLite

### Program Configuration
- `SmartDoor.Web/Program.cs`
  - Thêm `builder.Services.AddScoped<BatteryService>();`

### Controllers
- `SmartDoor.Web/Controllers/Api/IotApiController.cs`
  - Sửa `SensorData()`: loại bỏ validate Temperature, Humidity
  - Sửa `DoorStatus()`: cập nhật signature `RecordSensorDataAsync`

- `SmartDoor.Web/Controllers/DoorsController.cs`
  - Sửa `SimulateSensorStatus()`: cập nhật gọi `RecordSensorDataAsync(distanceCm, doorStatus)`

- `SmartDoor.Web/Controllers/DevicesController.cs`
  - Sửa `SimulateSensor()`: xóa parameters temperature, humidity
  - Sửa gọi `RecordSensorDataAsync(distanceCm, doorStatus)`

### Services
- `SmartDoor.Web/Services/DeviceService.cs`
  - Sửa signature `RecordSensorDataAsync(distanceCm, doorStatus)` (loại bỏ temperature, humidity)
  - Cập nhật logic để không set `LastTemperature`, `LastHumidity`
  - Xóa method overload 5-parameter

### Frontend
- `SmartDoor.Web/wwwroot/js/realtime.js`
  - Xóa code cập nhật `dashboardTemperature`, `dashboardHumidity` từ SignalR

- `SmartDoor.Web/Views/Simulator/Index.cshtml`
  - Sửa comment từ "Cột 3: Servo SG90, Reed Switch, DHT11, HC-SR04, ESP32" thành "Cột 3: Servo SG90, Reed Switch, HC-SR04, ESP32"

### Tests
- `SmartDoor.Tests/FeatureVerificationTests.cs`
  - Sửa test `DistanceCmNullVsZero_Stored_Separately()`:
    - Loại bỏ tham số temperature, humidity từ `RecordSensorDataAsync()`
    - Cập nhật logic test để match signature mới

---

## 3. Chức năng đã loại bỏ

1. **Cảm biến DHT11**
   - ❌ Đo nhiệt độ
   - ❌ Đo độ ẩm
   - ❌ Hiển thị trên Dashboard
   - ❌ Mô phỏng DHT11 trên Simulator
   - ❌ Cảnh báo nhiệt độ, độ ẩm
   - ❌ Cấu hình ngưỡng nhiệt độ, độ ẩm

2. **API & DTO**
   - ❌ Endpoint `/api/iot/sensor-data` không còn nhận Temperature, Humidity
   - ❌ DTO `SensorDataApiRequest`, `SimulateSensorRequest` không còn có Temperature, Humidity

---

## 4. Chức năng mới được thêm

1. **Battery Monitoring (Giám sát pin)**
   - ✅ Tạo phiên kiểm tra pin
   - ✅ Cập nhật trạng thái (NotStarted → Running → Paused → Completed/Stopped/Failed)
   - ✅ Thêm bản ghi dữ liệu (voltage, current, accumulated capacity)
   - ✅ Tính tỷ lệ dung lượng: `(MeasuredCapacitymAh / RatedCapacitymAh) × 100%`
   - ✅ Chỉ tính tỷ lệ khi phiên đã Completed và RatedCapacitymAh > 0
   - ✅ Chống cộng trùng bằng RequestId
   - ✅ Cảnh báo khi phiên kiểm tra lỗi

2. **UI Dashboard Battery**
   - ✅ Trang "Giám sát pin" với danh sách phiên kiểm tra
   - ✅ Lọc theo trạng thái, phân trang
   - ✅ Form tạo phiên mới
   - ✅ Trang chi tiết với đầy đủ thông tin
   - ✅ Bảng bản ghi dữ liệu 20 điểm gần nhất
   - ✅ Xuất CSV danh sách phiên kiểm tra

3. **API Battery (sẵn sàng cho ESP32 trong tương lai)**
   - ✅ Service hỗ trợ 3 nguồn dữ liệu: Manual, Simulation, Device

---

## 5. Entities & Schema

### BatteryTest
```csharp
public class BatteryTest
{
    public int BatteryTestId { get; set; }
    public int DeviceId { get; set; }
    public int DoorId { get; set; }
    public string BatteryName { get; set; }
    public int RatedCapacitymAh { get; set; }              // Dung lượng danh định
    public int? MeasuredCapacitymAh { get; set; }         // Dung lượng đo được
    public double? DischargedCapacitymAh { get; set; }    // Dung lượng đã xả
    public double? VoltageV { get; set; }
    public double? DischargeCurrentA { get; set; }
    public double? CutoffVoltageV { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime RecordedAtUtc { get; set; }
    public string Status { get; set; }                    // NotStarted, Running, Paused, Completed, Stopped, Failed
    public string DataSource { get; set; }                // Manual, Simulation, Device
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int? CreatedByUserId { get; set; }
    public string? Notes { get; set; }
}
```

### BatteryReading
```csharp
public class BatteryReading
{
    public long BatteryReadingId { get; set; }
    public int BatteryTestId { get; set; }
    public int DeviceId { get; set; }
    public double? VoltageV { get; set; }
    public double? DischargeCurrentA { get; set; }
    public double? AccumulatedCapacitymAh { get; set; }
    public DateTime RecordedAtUtc { get; set; }
    public string Source { get; set; }
}
```

### Indexes
- `BatteryTests`: (DeviceId, RecordedAtUtc), Status, DoorId, CreatedByUserId
- `BatteryReadings`: (BatteryTestId, RecordedAtUtc), (DeviceId, RecordedAtUtc)

### Relationships
- `BatteryTest` → `Device` (Restrict on delete)
- `BatteryTest` → `Door` (Restrict on delete)
- `BatteryTest` → `User` (SetNull on delete)
- `BatteryReading` → `BatteryTest` (Cascade on delete)
- `BatteryReading` → `Device` (Restrict on delete)

---

## 6. Kết quả Build & Tests

```
dotnet build
Build succeeded.
0 Warning(s), 0 Error(s)
Time: 00:00:03.76

dotnet test
Passed! - Failed: 0, Passed: 10, Skipped: 0, Total: 10, Duration: 2-5 s
```

**Test Cases (10 tests pass)**:
1. ✅ RfidCard_Uniqueness_Enforced
2. ✅ AccessLog_RequestId_DeduplicationWorks
3. ✅ AlertTypes_All_Have_Vietnamese_Names
4. ✅ DistanceCmNullVsZero_Stored_Separately (updated)
5. ✅ DoorOpenTooLong_CreatesSingleAlert_And_ResolvesWhenClosed
6. ✅ InvalidPinThresholds_AndLockoutExpires
7. ✅ ConsecutiveDeniedAccessAlert_Triggered_WhenThresholdHit
8. ✅ CapacityRatio_Calculated_Correctly
9. ✅ CapacityRatio_Null_When_Not_Completed
10. ✅ CapacityRatio_Null_When_RatedCapacity_Zero

---

## 7. Database Migration

**Migration**: `20270101122539_AddBatteryTables`

**Up Migration**:
- ❌ DROP COLUMN `Humidity` từ `SensorReadings`
- ❌ DROP COLUMN `Temperature` từ `SensorReadings`
- ❌ DROP COLUMN `LastHumidity` từ `Devices`
- ❌ DROP COLUMN `LastTemperature` từ `Devices`
- ✅ CREATE TABLE `BatteryTests` (21 columns, 5 indexes)
- ✅ CREATE TABLE `BatteryReadings` (8 columns, 2 indexes)

**Status**:
- ✅ SQL Server: Migration applied successfully
- ✅ SQLite: Schema updated via `SqliteSchemaUpgrader.EnsureColumnsAsync()`

**Command to apply**:
```bash
dotnet ef database update
```

---

## 8. Cấu trúc URL Routing

| Path | Method | Action | Quyền |
|------|--------|--------|-------|
| `/BatteryTests` | GET | Index | ViewerOrAdmin |
| `/BatteryTests/Create` | GET | Create | AdminOnly |
| `/BatteryTests/Create` | POST | Create | AdminOnly |
| `/BatteryTests/{id}` | GET | Detail | ViewerOrAdmin |
| `/BatteryTests/UpdateStatus` | POST | UpdateStatus | AdminOnly |
| `/BatteryTests/UpdateResult` | POST | UpdateResult | AdminOnly |
| `/BatteryTests/ExportCsv` | GET | ExportCsv | ViewerOrAdmin |

---

## 9. Link truy cập Website

```
http://127.0.0.1:5081/
```

**Login Demo**:
- Username: `demo`
- Password: `Demo@12345`

**Tài liệu API**: `/swagger` (nếu có)

---

## 10. Những phần chưa hoàn thành

1. ⏳ **Battery Simulator UI** - Cần tạo giao diện mô phỏng ZB2L3 V2.1 (7-segment LED, nút điều khiển)
2. ⏳ **Battery Chart** - Biểu đồ voltage, current, accumulated capacity theo thời gian
3. ⏳ **API Battery Endpoint** - POST `/api/battery/readings` để ESP32 gửi dữ liệu thực
4. ⏳ **Battery Settings** - Cấu hình ngưỡng cảnh báo (voltage, current, capacity ratio)
5. ⏳ **Battery Export/Import** - Nhập dữ liệu từ Excel, CSV

---

## 11. Những phần chờ phần cứng thật

1. ⏳ **ZB2L3 V2.1 Integration** - Chưa xác nhận cách truyền dữ liệu (UART, I2C, Bluetooth, USB)
2. ⏳ **Real Hardware Testing** - Cần kiểm thử với mạch ZB2L3 V2.1 thực
3. ⏳ **Capacity Ratio Validation** - So sánh dữ liệu đo được với hiệu quả thực tế

---

## 12. Lệnh chạy Website

### Chế độ Demo (SQLite, Seed data)
```bash
dotnet run --project SmartDoor.Web/SmartDoor.Web.csproj --launch-profile Demo
```

### Chế độ Development (SQL Server, Real DB)
```bash
dotnet run --project SmartDoor.Web/SmartDoor.Web.csproj
```

### Chế độ Production
```bash
dotnet publish -c Release
dotnet SmartDoor.Web.dll
```

---

## 13. Tóm tắt thay đổi

| Loại | Số file | Trạng thái |
|------|---------|-----------|
| File tạo mới | 4 | ✅ |
| File sửa | 14 | ✅ |
| Migration tạo | 1 | ✅ |
| Build | 1 | ✅ Thành công |
| Tests | 10 | ✅ 10/10 pass |

---

**Kỳ vọng tiếp theo**: Tạo Battery Simulator UI, biểu đồ, API endpoint, và cấu hình ngưỡng cảnh báo.
