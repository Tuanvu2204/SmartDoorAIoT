# Sơ đồ ERD – SMART DOOR AIoT

```mermaid
erDiagram
    Users ||--o{ UserRoles : has
    Roles ||--o{ UserRoles : assigned
    Users ||--o{ RfidCards : owns
    Users ||--o{ AccessPermissions : granted
    Doors ||--o{ AccessPermissions : controls
    Doors ||--o{ Devices : hosts
    Devices ||--o{ SensorReadings : records
    Users ||--o{ AccessLogs : scans
    Doors ||--o{ AccessLogs : logs
    Doors ||--o{ Alerts : raises
    Users ||--o{ FaceProfiles : stores
```

Đầy đủ 11 bảng nghiệp vụ (`Users`, `Roles`, `UserRoles`, `Doors`, `Devices`, `RfidCards`, `AccessPermissions`, `AccessLogs`, `Alerts`, `SensorReadings`, `FaceProfiles`) cộng bảng `SystemSettings`.
- Lưu thời gian theo UTC, hiển thị & nhập lịch theo giờ Việt Nam UTC+7.
- Unique index trên `Users.Email`, `Roles.RoleName`, `Devices.DeviceCode`, `RfidCards.CardUid`.
- Unique index chống ghi trùng trên `AccessLogs(Source, DeviceId, RequestId)`.

