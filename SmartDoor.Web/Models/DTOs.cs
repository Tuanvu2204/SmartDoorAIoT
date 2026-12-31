namespace SmartDoor.Web.Models;

public class AccessCheckRequest
{
    public int DoorId { get; set; }
    public int? DeviceId { get; set; }
    public string CardUid { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string Source { get; set; } = AccessSource.Simulator;
    public string AuthMethod { get; set; } = AuthMethods.Rfid;
}

public class AccessCheckResponse
{
    public bool IsConflict { get; set; }
    public bool IsValidationError { get; set; }
    public string? ErrorMessage { get; set; }

    public long LogId { get; set; }
    public string RequestId { get; set; } = string.Empty;
    public string Decision { get; set; } = AccessResults.Denied;
    public string DecisionText => AccessResults.ToVietnamese(Decision);
    public string Reason { get; set; } = string.Empty;
    public string CardUid { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public int? UserId { get; set; }
    public int DoorId { get; set; }
    public string DoorName { get; set; } = string.Empty;
    public DateTime AccessTimeUtc { get; set; }
    public string AccessTimeVn { get; set; } = string.Empty;
    public bool Simulation { get; set; }
    public bool Actuate { get; set; }
    public bool DuplicateReplayed { get; set; }
}

public class DeviceAccessApiRequest
{
    public string CardUid { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string DeviceCode { get; set; } = string.Empty;
    public int? DoorId { get; set; }
}

public class DoorStatusApiRequest
{
    public string DeviceCode { get; set; } = string.Empty;
    public string DoorStatus { get; set; } = string.Empty;
}

public class SensorDataApiRequest
{
    public string DeviceCode { get; set; } = string.Empty;
    public double? Temperature { get; set; }
    public double? Humidity { get; set; }
    public double? DistanceCm { get; set; }
    public string? DoorStatus { get; set; }
}

public class HeartbeatApiRequest
{
    public string DeviceCode { get; set; } = string.Empty;
    public int? Rssi { get; set; }
}

public class SimulateScanRequest
{
    public int DoorId { get; set; }
    public string CardUid { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
}

public class SimulateSensorRequest
{
    public int DeviceId { get; set; }
    public double? Temperature { get; set; }
    public double? Humidity { get; set; }
    public double? DistanceCm { get; set; }
    public string? DoorStatus { get; set; }
}

public class DevicePinApiRequest
{
    public string DeviceCode { get; set; } = string.Empty;
    public int? DoorId { get; set; }
    public int? UserId { get; set; }
    public string Pin { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
}

public class SimulatePinRequest
{
    public int DoorId { get; set; }
    public int? UserId { get; set; }
    public string Pin { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
}

public class PingStatusDto
{
    public string? Server { get; set; }
    public string? Sender { get; set; }
    public int Count { get; set; }
    public int? Signal { get; set; }
    public string? LastSeen { get; set; }
    public bool Online { get; set; }
    public string? Error { get; set; }
}

