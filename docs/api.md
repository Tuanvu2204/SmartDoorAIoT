# Tài liệu API – VDK (Smart Door AIoT)

- **Chế độ Demo (chỉ chạy trên máy):** `http://127.0.0.1:5081` (`SmartDoor:DemoMode = true`).
- **Phân biệt cổng cũ:** `SmartDoorPing` cũ chạy ở cổng `5080`, không dùng cho website VDK.
- **Chế độ ghép mạch thật:** Dùng địa chỉ IP LAN của laptop theo cấu hình riêng (không bật truy cập công khai), xác thực bắt buộc qua header `X-Device-Key` cấu hình bằng biến môi trường hoặc `dotnet user-secrets` dưới khóa `SmartDoor:DeviceApiKeys:<deviceCode>`.
- **An toàn phần cứng:** Mọi phản hồi luôn giữ `actuate: false` và `actuateEnabled: false` trong đợt sửa này.

## 1. `POST /api/iot/device/heartbeat`
Header: `X-Device-Key: <khóa-thiết-bị>`
```json
{
  "deviceCode": "ESP32-DOOR-01",
  "rssi": -58
}
```
Phản hồi `200 OK`:
```json
{
  "ok": true,
  "status": "Online",
  "lastSeen": "2026-12-31T14:00:00Z"
}
```

## 2. `POST /api/iot/sensor-data`
Header: `X-Device-Key: <khóa-thiết-bị>`
```json
{
  "deviceCode": "ESP32-DOOR-01",
  "temperature": 27.5,
  "humidity": 62.0,
  "distanceCm": 77.0,
  "doorStatus": "Closed"
}
```
Phản hồi `200 OK`: `{ "ok": true, "distanceCm": 77.0 }`. Giá trị `distanceCm` là `null` nếu chưa đo (phân biệt rõ với `0`).

## 3. `POST /api/iot/door/status`
Header: `X-Device-Key: <khóa-thiết-bị>`
```json
{
  "deviceCode": "ESP32-DOOR-01",
  "doorStatus": "Open"
}
```

## 4. `POST /api/access/request` (RFID)
Header: `X-Device-Key: <khóa-thiết-bị>`
```json
{
  "deviceCode": "ESP32-DOOR-01",
  "cardUid": "A1B2C301",
  "requestId": "req-001"
}
```
Phản hồi `200 OK`:
```json
{
  "decision": "Allowed",
  "reason": "Thẻ hợp lệ, có quyền truy cập tại Cửa thông minh.",
  "requestId": "req-001",
  "simulation": false,
  "actuate": false
}
```

## 5. `POST /api/access/pin` (PIN)
Header: `X-Device-Key: <khóa-thiết-bị>`
```json
{
  "deviceCode": "ESP32-DOOR-01",
  "userId": 2,
  "pin": "123456",
  "requestId": "pin-001"
}
```
Phản hồi `200 OK` (cùng cấu trúc với `/api/access/request`). Thiếu hoặc sai `X-Device-Key` trả `401 Unauthorized`.

## 6. `GET /api/analytics/summary?range=today|7d|30d`
Yêu cầu đăng nhập `Viewer` hoặc `Admin`. Chỉ thống kê theo `PrimaryDoorId` hiện tại.
