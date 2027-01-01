using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartDoor.Web.Models;

public class User
{
    [Key]
    public int UserId { get; set; }

    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Status { get; set; } = EntityStatus.Active;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    public string? PinHash { get; set; }
    public int PinFailedCount { get; set; }
    public DateTime? PinLockoutEndUtc { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<RfidCard> RfidCards { get; set; } = new List<RfidCard>();
    public ICollection<AccessPermission> AccessPermissions { get; set; } = new List<AccessPermission>();
    public ICollection<AccessLog> AccessLogs { get; set; } = new List<AccessLog>();
    public ICollection<FaceProfile> FaceProfiles { get; set; } = new List<FaceProfile>();
}

public class Role
{
    [Key]
    public int RoleId { get; set; }

    [Required, MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class UserRole
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
}

public class Door
{
    [Key]
    public int DoorId { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    /// <summary>Trạng thái vận hành: Active / Paused (tách khỏi cảm biến).</summary>
    [Required, MaxLength(30)]
    public string Status { get; set; } = EntityStatus.Active;

    /// <summary>Trạng thái cảm biến: Unknown / Closed / Open.</summary>
    [Required, MaxLength(30)]
    public string SensorStatus { get; set; } = DoorSensorStatus.Unknown;

    public DateTime? LastSensorUpdateUtc { get; set; }

    public ICollection<Device> Devices { get; set; } = new List<Device>();
    public ICollection<AccessPermission> AccessPermissions { get; set; } = new List<AccessPermission>();
    public ICollection<AccessLog> AccessLogs { get; set; } = new List<AccessLog>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
}

public class Device
{
    [Key]
    public int DeviceId { get; set; }

    [Required, MaxLength(120)]
    public string DeviceName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string DeviceCode { get; set; } = string.Empty;

    public int DoorId { get; set; }
    public Door Door { get; set; } = null!;

    public DateTime? LastSeen { get; set; }

    /// <summary>Waiting / Online / Offline</summary>
    [Required, MaxLength(30)]
    public string Status { get; set; } = DeviceConnectionStatus.Waiting;

    public bool IsSimulated { get; set; }

    public int SignalCount { get; set; }
    public int? LastRssi { get; set; }
    public double? LastDistanceCm { get; set; }

    public ICollection<SensorReading> SensorReadings { get; set; } = new List<SensorReading>();
    public ICollection<BatteryTest> BatteryTests { get; set; } = new List<BatteryTest>();
    public ICollection<BatteryReading> BatteryReadings { get; set; } = new List<BatteryReading>();
}

public class RfidCard
{
    [Key]
    public int CardId { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    [Required, MaxLength(32)]
    public string CardUid { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Status { get; set; } = EntityStatus.Active;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AccessPermission
{
    [Key]
    public int PermissionId { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int DoorId { get; set; }
    public Door Door { get; set; } = null!;

    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AccessLog
{
    [Key]
    public long LogId { get; set; }

    public int? UserId { get; set; }
    public User? User { get; set; }

    public int DoorId { get; set; }
    public Door Door { get; set; } = null!;

    public int? DeviceId { get; set; }
    public Device? Device { get; set; }

    [Required, MaxLength(32)]
    public string CardUidAtScan { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string AuthMethod { get; set; } = AuthMethods.Rfid;

    [Required, MaxLength(30)]
    public string Result { get; set; } = AccessResults.Denied;

    [Required, MaxLength(300)]
    public string Reason { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Source { get; set; } = AccessSource.Simulator;

    [Required, MaxLength(80)]
    public string RequestId { get; set; } = string.Empty;

    public DateTime AccessTime { get; set; } = DateTime.UtcNow;
}

public class Alert
{
    [Key]
    public int AlertId { get; set; }

    public int? DoorId { get; set; }
    public Door? Door { get; set; }

    [Required, MaxLength(60)]
    public string Type { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Severity { get; set; } = AlertSeverities.Warning;

    [Required, MaxLength(30)]
    public string Source { get; set; } = AccessSource.Simulator;

    [Required, MaxLength(400)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsResolved { get; set; }

    public int? ResolvedByUserId { get; set; }
    public User? ResolvedByUser { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }

    [MaxLength(120)]
    public string? IncidentKey { get; set; }
}

public class SensorReading
{
    [Key]
    public long ReadingId { get; set; }

    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public double? DistanceCm { get; set; }

    [MaxLength(30)]
    public string? DoorStatus { get; set; }

    [Required, MaxLength(30)]
    public string Source { get; set; } = AccessSource.Simulator;

    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Phiên kiểm tra dung lượng pin ZB2L3.</summary>
public class BatteryTest
{
    [Key]
    public int BatteryTestId { get; set; }

    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    public int DoorId { get; set; }
    public Door Door { get; set; } = null!;

    [Required, MaxLength(120)]
    public string BatteryName { get; set; } = string.Empty;

    /// <summary>Dung lượng danh định (mAh).</summary>
    public int RatedCapacitymAh { get; set; }

    /// <summary>Dung lượng đo được (mAh).</summary>
    public int? MeasuredCapacitymAh { get; set; }

    /// <summary>Dung lượng đã xả (mAh/Ah).</summary>
    public double? DischargedCapacitymAh { get; set; }

    /// <summary>Điện áp hiện tại (V).</summary>
    public double? VoltageV { get; set; }

    /// <summary>Dòng điện xả (A).</summary>
    public double? DischargeCurrentA { get; set; }

    /// <summary>Điện áp ngắt xả (V).</summary>
    public double? CutoffVoltageV { get; set; }

    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Chưa đo / Đang đo / Tạm dừng / Hoàn thành / Đã dừng / Lỗi thiết bị.</summary>
    [Required, MaxLength(30)]
    public string Status { get; set; } = BatteryTestStatus.NotStarted;

    /// <summary>Thủ công / Mô phỏng / Thiết bị thật.</summary>
    [Required, MaxLength(30)]
    public string DataSource { get; set; } = DataSourceType.Manual;

    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }

    public int? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public string? Notes { get; set; }
}

/// <summary>Từng bản ghi dữ liệu trong quá trình kiểm tra pin (optional, cho biểu đồ chi tiết).</summary>
public class BatteryReading
{
    [Key]
    public long BatteryReadingId { get; set; }

    public int BatteryTestId { get; set; }
    public BatteryTest BatteryTest { get; set; } = null!;

    public int DeviceId { get; set; }
    public Device Device { get; set; } = null!;

    /// <summary>Điện áp tại điểm đọc (V).</summary>
    public double? VoltageV { get; set; }

    /// <summary>Dòng điện xả tại điểm đọc (A).</summary>
    public double? DischargeCurrentA { get; set; }

    /// <summary>Dung lượng đã xả tích lũy đến điểm này (mAh).</summary>
    public double? AccumulatedCapacitymAh { get; set; }

    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    [Required, MaxLength(30)]
    public string Source { get; set; } = DataSourceType.Manual;
}

public class FaceProfile
{
    [Key]
    public int FaceProfileId { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    [Required]
    public string EmbeddingData { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ModelVersion { get; set; } = "unconfigured";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class SystemSetting
{
    [Key]
    public int SettingId { get; set; }

    [Required, MaxLength(120)]
    public string SystemName { get; set; } = "SMART DOOR AIoT";

    public int OfflineThresholdSeconds { get; set; } = 15;
    public int ConsecutiveDeniedThreshold { get; set; } = 3;
    public int DoorOpenThresholdSeconds { get; set; } = 60;
    public bool ShowSampleData { get; set; } = true;
    public int? PrimaryDoorId { get; set; }
    public string? SeedVersion { get; set; }
    public DateTime? SeedCompletedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

