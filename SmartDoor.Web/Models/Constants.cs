namespace SmartDoor.Web.Models;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Viewer = "Viewer";
    public const string Member = "Member";
}

public static class EntityStatus
{
    public const string Active = "Active";
    public const string Locked = "Locked";
    public const string Revoked = "Revoked";
    public const string Paused = "Paused";
}

public static class DoorSensorStatus
{
    public const string Unknown = "Unknown";
    public const string Closed = "Closed";
    public const string Open = "Open";

    public static string ToVietnamese(string? status) => status switch
    {
        Closed => "Đóng",
        Open => "Mở",
        _ => "Chưa có dữ liệu"
    };
}

public static class DeviceConnectionStatus
{
    public const string Waiting = "Waiting";
    public const string Online = "Online";
    public const string Offline = "Offline";

    public static string ToVietnamese(string? status) => status switch
    {
        Online => "Online",
        Offline => "Offline",
        _ => "Đang chờ"
    };
}

public static class AccessSource
{
    public const string Simulator = "Simulation";
    public const string Esp32 = "ESP32";
    public const string Api = "API";

    public static string ToVietnamese(string? source) => source switch
    {
        Simulator => "Mô phỏng",
        Esp32 => "ESP32",
        _ => source ?? "Không rõ"
    };
}

public static class AuthMethods
{
    public const string Rfid = "RFID";
    public const string Pin = "PIN";
    public const string Face = "FACE";
}

public static class AccessResults
{
    public const string Allowed = "Allowed";
    public const string Denied = "Denied";

    public static string ToVietnamese(string? result) => result switch
    {
        Allowed => "Được phép",
        Denied => "Bị từ chối",
        _ => result ?? "Không rõ"
    };
}

public static class AlertSeverities
{
    public const string Info = "Info";
    public const string Warning = "Warning";
    public const string High = "High";
    public const string Critical = "Critical";

    public static string ToVietnamese(string? s) => s switch
    {
        Critical => "Nghiêm trọng",
        High => "Cao",
        Warning => "Cảnh báo",
        _ => "Thông tin"
    };
}

public static class AlertTypes
{
    public const string ConsecutiveDenied = "ConsecutiveDenied";
    public const string DeviceOffline = "DeviceOffline";
    public const string DeviceRecovered = "DeviceRecovered";
    public const string DoorStatusChanged = "DoorStatusChanged";
    public const string DoorOpenTooLong = "DoorOpenTooLong";
    public const string BatteryTestFailed = "BatteryTestFailed";
    public const string BatteryVoltageOutOfRange = "BatteryVoltageOutOfRange";
    public const string BatteryCurrentOutOfRange = "BatteryCurrentOutOfRange";
    public const string BatteryCapacityLow = "BatteryCapacityLow";
}

/// <summary>Trạng thái phiên kiểm tra pin.</summary>
public static class BatteryTestStatus
{
    public const string NotStarted = "NotStarted";
    public const string Running = "Running";
    public const string Paused = "Paused";
    public const string Completed = "Completed";
    public const string Stopped = "Stopped";
    public const string Failed = "Failed";

    public static string ToVietnamese(string? status) => status switch
    {
        NotStarted => "Chưa đo",
        Running => "Đang đo",
        Paused => "Tạm dừng",
        Completed => "Hoàn thành",
        Stopped => "Đã dừng",
        Failed => "Lỗi thiết bị",
        _ => "Không rõ"
    };
}

/// <summary>Nguồn dữ liệu pin.</summary>
public static class DataSourceType
{
    public const string Manual = "Manual";
    public const string Simulation = "Simulation";
    public const string Device = "Device";

    public static string ToVietnamese(string? source) => source switch
    {
        Manual => "Nhập thủ công",
        Simulation => "Mô phỏng",
        Device => "Thiết bị thật",
        _ => "Không rõ"
    };
}

