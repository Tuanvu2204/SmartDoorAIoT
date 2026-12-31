# Tài liệu API – SMART DOOR AIoT

## 1. Xác thực thiết bị
Tất cả API thiết bị (`/api/access/request`, `/api/iot/*`) yêu cầu header `X-Device-Key` (cấu hình trong `SmartDoor:DeviceApiKeys`). Nếu chưa cấu hình hoặc sai khóa, server trả HTTP `401 Unauthorized`.

## 2. Danh sách Endpoint

### `POST /api/simulator/scan` (Admin + AntiForgery Token)
Dùng cho hộp thoại “Thử quét thẻ” trên Dashboard.
```json
{
  "doorId": 1,
  "cardUid": "A1B2C301",
  "requestId": "sim-123e4567-e89b-12d3-a456-426614174000"
}
```
- `200 OK`: trả quyết định (`Allowed` / `Denied`), lý do, `simulation: true`, `actuate: false`.
- `400 Bad Request`: UID hoặc requestId không hợp lệ.
- `409 Conflict`: trùng `requestId` nhưng khác dữ liệu.

### `POST /api/access/request` (Device API Key)
```json
{
  "deviceCode": "ESP32-DOOR-01",
  "cardUid": "A1B2C301",
  "requestId": "esp32-0001",
  "doorId": 1
}
```
Trả `200 OK`:
```json
{
  "decision": "Allowed",
  "reason": "Thẻ hợp lệ, có quyền truy cập tại Cửa chính.",
  "requestId": "esp32-0001",
  "simulation": false,
  "actuate": false
}
```

### `POST /api/iot/device/heartbeat`
```json
{ "deviceCode": "ESP32-DOOR-01", "rssi": -55 }
```

### `POST /api/iot/door/status`
```json
{ "deviceCode": "ESP32-DOOR-01", "doorStatus": "Open" }
```

### `POST /api/iot/sensor-data`
```json
{ "deviceCode": "ESP32-DOOR-01", "temperature": 27.5, "humidity": 62.0, "doorStatus": "Closed" }
```

### `GET /api/iot/config?deviceCode=ESP32-DOOR-01`
Trả ngưỡng `offlineThresholdSeconds` và `actuateEnabled: false`.

### `GET /api/analytics/summary?range=today|7d|30d` (Cookie Auth: Admin/Viewer)
Trả tổng lượt quét, được phép, bị từ chối, cảnh báo chưa xử lý, số người dùng hoạt động.

### `POST /api/ai/recognize`
Trả `501 Not Implemented` – chưa cấu hình camera và AI trong giai đoạn này.

