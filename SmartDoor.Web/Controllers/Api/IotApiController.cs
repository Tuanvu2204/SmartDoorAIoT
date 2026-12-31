using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers.Api;

[ApiController]
public class IotApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly AccessService _access;
    private readonly DeviceService _devices;
    private readonly SystemSettingService _settings;
    private readonly DoorScopeService _doorScope;
    private readonly IConfiguration _config;

    public IotApiController(ApplicationDbContext db, AccessService access, DeviceService devices, SystemSettingService settings, DoorScopeService doorScope, IConfiguration config)
    {
        _db = db;
        _access = access;
        _devices = devices;
        _settings = settings;
        _doorScope = doorScope;
        _config = config;
    }

    private async Task<(bool Ok, Device? Device, IActionResult? Error)> AuthenticateDeviceAsync(string deviceCode)
    {
        var headerName = _config["SmartDoor:DeviceApiKeyHeader"] ?? "X-Device-Key";
        var apiKey = Request.Headers[headerName].FirstOrDefault();
        var configuredKeys = _config.GetSection("SmartDoor:DeviceApiKeys").Get<Dictionary<string, string>>();

        if (configuredKeys == null || configuredKeys.Count == 0 || string.IsNullOrWhiteSpace(apiKey))
        {
            return (false, null, Unauthorized(new { error = "Chưa cấu hình hoặc thiếu khóa xác thực thiết bị." }));
        }

        if (!configuredKeys.TryGetValue(deviceCode, out var expected) || !string.Equals(expected, apiKey, StringComparison.Ordinal))
        {
            return (false, null, Unauthorized(new { error = "Khóa xác thực thiết bị không hợp lệ." }));
        }

        var device = await _db.Devices.Include(d => d.Door).FirstOrDefaultAsync(d => d.DeviceCode == deviceCode);
        if (device == null)
        {
            return (false, null, Unauthorized(new { error = "Thiết bị chưa được đăng ký trong hệ thống." }));
        }

        return (true, device, null);
    }

    [HttpPost("/api/access/request")]
    public async Task<IActionResult> AccessRequest([FromBody] DeviceAccessApiRequest req)
    {
        var auth = await AuthenticateDeviceAsync(req.DeviceCode ?? "");
        if (!auth.Ok) return auth.Error!;

        var device = auth.Device!;
        if (req.DoorId.HasValue && req.DoorId.Value != device.DoorId)
        {
            return BadRequest(new { error = "Cửa gửi lên không khớp với thiết bị đã liên kết." });
        }

        var result = await _access.EvaluateAndLogAsync(new AccessCheckRequest
        {
            DoorId = device.DoorId,
            DeviceId = device.DeviceId,
            CardUid = req.CardUid,
            RequestId = req.RequestId,
            Source = device.IsSimulated ? AccessSource.Simulator : AccessSource.Esp32,
            AuthMethod = AuthMethods.Rfid
        });

        if (result.IsValidationError) return BadRequest(new { error = result.ErrorMessage });
        if (result.IsConflict) return Conflict(new { error = result.ErrorMessage });

        return Ok(new
        {
            decision = result.Decision,
            reason = result.Reason,
            requestId = result.RequestId,
            simulation = result.Simulation,
            actuate = false
        });
    }

    [HttpPost("/api/access/pin")]
    public async Task<IActionResult> AccessPin([FromBody] DevicePinApiRequest req)
    {
        var auth = await AuthenticateDeviceAsync(req.DeviceCode ?? "");
        if (!auth.Ok) return auth.Error!;

        var device = auth.Device!;
        if (req.DoorId.HasValue && req.DoorId.Value != device.DoorId)
        {
            return BadRequest(new { error = "Cửa gửi lên không khớp với thiết bị đã liên kết." });
        }

        var result = await _access.EvaluatePinAndLogAsync(
            device.DoorId,
            device.DeviceId,
            req.UserId,
            req.Pin,
            req.RequestId,
            device.IsSimulated ? AccessSource.Simulator : AccessSource.Esp32);

        if (result.IsValidationError) return BadRequest(new { error = result.ErrorMessage });
        if (result.IsConflict) return Conflict(new { error = result.ErrorMessage });

        return Ok(new
        {
            decision = result.Decision,
            reason = result.Reason,
            requestId = result.RequestId,
            simulation = result.Simulation,
            actuate = false
        });
    }

    [HttpPost("/api/iot/door/status")]
    public async Task<IActionResult> DoorStatus([FromBody] DoorStatusApiRequest req)
    {
        var auth = await AuthenticateDeviceAsync(req.DeviceCode ?? "");
        if (!auth.Ok) return auth.Error!;

        var updated = await _devices.RecordSensorDataAsync(
            auth.Device!.DeviceId, null, null, req.DoorStatus,
            auth.Device.IsSimulated ? AccessSource.Simulator : AccessSource.Esp32);

        return Ok(new { ok = true, doorStatus = updated?.Door.SensorStatus });
    }

    [HttpPost("/api/iot/sensor-data")]
    public async Task<IActionResult> SensorData([FromBody] SensorDataApiRequest req)
    {
        var auth = await AuthenticateDeviceAsync(req.DeviceCode ?? "");
        if (!auth.Ok) return auth.Error!;

        if (req.Temperature is < -40 or > 100 || req.Humidity is < 0 or > 100 || req.DistanceCm is < 0 or > 500)
        {
            return BadRequest(new { error = "Giá trị nhiệt độ, độ ẩm hoặc khoảng cách nằm ngoài phạm vi hợp lệ." });
        }

        await _devices.RecordSensorDataAsync(
            auth.Device!.DeviceId, req.Temperature, req.Humidity, req.DistanceCm, req.DoorStatus,
            auth.Device.IsSimulated ? AccessSource.Simulator : AccessSource.Esp32);

        return Ok(new { ok = true, distanceCm = req.DistanceCm });
    }

    [HttpPost("/api/iot/device/heartbeat")]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatApiRequest req)
    {
        var auth = await AuthenticateDeviceAsync(req.DeviceCode ?? "");
        if (!auth.Ok) return auth.Error!;

        var updated = await _devices.RecordHeartbeatAsync(auth.Device!.DeviceId, req.Rssi, requireSimulated: false);
        return Ok(new { ok = true, status = updated?.Status, lastSeen = updated?.LastSeen });
    }

    [HttpGet("/api/iot/config")]
    public async Task<IActionResult> GetConfig([FromQuery] string deviceCode)
    {
        var auth = await AuthenticateDeviceAsync(deviceCode ?? "");
        if (!auth.Ok) return auth.Error!;

        var setting = await _settings.GetCurrentAsync();
        return Ok(new
        {
            deviceCode = auth.Device!.DeviceCode,
            doorId = auth.Device.DoorId,
            offlineThresholdSeconds = setting.OfflineThresholdSeconds,
            actuateEnabled = false
        });
    }

    [HttpGet("/api/analytics/summary")]
    [Authorize(Policy = "ViewerOrAdmin")]
    public async Task<IActionResult> Summary([FromQuery] string range = "today")
    {
        var nowVn = VietnamTime.ToVietnam(DateTime.UtcNow);
        var startVn = range switch
        {
            "7d" => nowVn.Date.AddDays(-6),
            "30d" => nowVn.Date.AddDays(-29),
            _ => nowVn.Date
        };
        var startUtc = VietnamTime.FromVietnamToUtc(startVn);

        var primaryDoorId = await _doorScope.GetPrimaryDoorIdAsync() ?? -1;
        var logs = _db.AccessLogs.AsNoTracking().Where(l => l.DoorId == primaryDoorId && l.AccessTime >= startUtc);
        return Ok(new
        {
            range,
            doorId = primaryDoorId > 0 ? primaryDoorId : (int?)null,
            totalScans = await logs.CountAsync(),
            allowedScans = await logs.CountAsync(l => l.Result == AccessResults.Allowed),
            deniedScans = await logs.CountAsync(l => l.Result == AccessResults.Denied),
            openAlerts = await _db.Alerts.CountAsync(a => !a.IsResolved && (a.DoorId == null || a.DoorId == primaryDoorId)),
            activeUsers = await _db.Users.CountAsync(u => u.Status == EntityStatus.Active)
        });
    }

    [HttpPost("/api/ai/recognize")]
    public IActionResult Recognize()
    {
        return StatusCode(501, new
        {
            error = "Chưa cấu hình camera và mô-đun AI nhận diện khuôn mặt cho giai đoạn này.",
            configured = false
        });
    }
}

