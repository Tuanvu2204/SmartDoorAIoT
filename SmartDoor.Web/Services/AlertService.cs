using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Services;

public class AlertService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<SmartDoorHub> _hub;
    private readonly SystemSettingService _settings;

    public AlertService(ApplicationDbContext db, IHubContext<SmartDoorHub> hub, SystemSettingService settings)
    {
        _db = db;
        _hub = hub;
        _settings = settings;
    }

    public async Task CheckConsecutiveDeniedAsync(int doorId, string source, DateTime nowUtc, CancellationToken ct = default)
    {
        var setting = await _settings.GetCurrentAsync(ct);
        var threshold = setting.ConsecutiveDeniedThreshold;
        if (threshold < 1) threshold = 3;

        var windowStart = nowUtc.AddMinutes(-5);
        var recentLogs = await _db.AccessLogs
            .AsNoTracking()
            .Where(l => l.DoorId == doorId && l.Source == source && l.AccessTime >= windowStart)
            .OrderByDescending(l => l.AccessTime)
            .ThenByDescending(l => l.LogId)
            .Take(threshold)
            .ToListAsync(ct);

        if (recentLogs.Count < threshold) return;
        if (!recentLogs.All(l => l.Result == AccessResults.Denied)) return;

        var incidentKey = $"CONSEC_DENIED:{doorId}:{source}";
        var hasOpen = await _db.Alerts.AnyAsync(a => a.IncidentKey == incidentKey && !a.IsResolved, ct);
        if (hasOpen) return;

        var door = await _db.Doors.AsNoTracking().FirstOrDefaultAsync(d => d.DoorId == doorId, ct);
        var doorName = door?.Name ?? $"Cửa #{doorId}";

        var alert = new Alert
        {
            DoorId = doorId,
            Type = AlertTypes.ConsecutiveDenied,
            Severity = AlertSeverities.High,
            Source = source,
            Message = $"Phát hiện {threshold} lần quét bị từ chối liên tiếp tại {doorName} (Nguồn: {AccessSource.ToVietnamese(source)}) trong vòng 5 phút.",
            CreatedAt = nowUtc,
            IsResolved = false,
            IncidentKey = incidentKey
        };

        _db.Alerts.Add(alert);
        await _db.SaveChangesAsync(ct);

        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("AlertCreated", new
        {
            alert.AlertId,
            alert.Message,
            alert.Severity,
            alert.Source,
            DoorName = doorName,
            CreatedAtVn = VietnamTime.Format(alert.CreatedAt)
        }, ct);
    }

    public async Task CreateDeviceOfflineAlertAsync(Device device, DateTime nowUtc, CancellationToken ct = default)
    {
        var incidentKey = $"DEVICE_OFFLINE:{device.DeviceId}";
        var hasOpen = await _db.Alerts.AnyAsync(a => a.IncidentKey == incidentKey && !a.IsResolved, ct);
        if (hasOpen) return;

        var source = device.IsSimulated ? AccessSource.Simulator : AccessSource.Esp32;
        var alert = new Alert
        {
            DoorId = device.DoorId,
            Type = AlertTypes.DeviceOffline,
            Severity = AlertSeverities.Warning,
            Source = source,
            Message = $"Thiết bị {device.DeviceName} ({device.DeviceCode}) mất tín hiệu (Offline).",
            CreatedAt = nowUtc,
            IsResolved = false,
            IncidentKey = incidentKey
        };

        _db.Alerts.Add(alert);
        await _db.SaveChangesAsync(ct);

        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("AlertCreated", new
        {
            alert.AlertId,
            alert.Message,
            alert.Severity,
            alert.Source,
            CreatedAtVn = VietnamTime.Format(alert.CreatedAt)
        }, ct);
    }

    public async Task ResolveDeviceOfflineAlertAsync(Device device, DateTime nowUtc, CancellationToken ct = default)
    {
        var incidentKey = $"DEVICE_OFFLINE:{device.DeviceId}";
        var openAlerts = await _db.Alerts
            .Where(a => a.IncidentKey == incidentKey && !a.IsResolved)
            .ToListAsync(ct);

        if (openAlerts.Count == 0) return;

        foreach (var a in openAlerts)
        {
            a.IsResolved = true;
            a.ResolvedAtUtc = nowUtc;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task CheckDoorOpenTooLongAsync(DateTime nowUtc, CancellationToken ct = default)
    {
        var setting = await _settings.GetCurrentAsync(ct);
        var thresholdSec = setting.DoorOpenThresholdSeconds;
        if (thresholdSec < 10) thresholdSec = 60;

        var doors = await _db.Doors.AsNoTracking().ToListAsync(ct);
        foreach (var door in doors)
        {
            if (door.SensorStatus == DoorSensorStatus.Open && door.LastSensorUpdateUtc.HasValue)
            {
                var openDuration = nowUtc - door.LastSensorUpdateUtc.Value;
                if (openDuration.TotalSeconds >= thresholdSec)
                {
                    var incidentKey = $"DOOR_OPEN_TOO_LONG:{door.DoorId}:{door.LastSensorUpdateUtc.Value:O}";
                    var exists = await _db.Alerts.AnyAsync(a => a.IncidentKey == incidentKey && !a.IsResolved, ct);
                    if (!exists)
                    {
                        var alert = new Alert
                        {
                            DoorId = door.DoorId,
                            Type = AlertTypes.DoorOpenTooLong,
                            Severity = AlertSeverities.Warning,
                            Source = AccessSource.Simulator,
                            Message = $"{door.Name} đang mở quá {thresholdSec} giây (cảm biến Reed Switch).",
                            CreatedAt = nowUtc,
                            IsResolved = false,
                            IncidentKey = incidentKey
                        };
                        _db.Alerts.Add(alert);
                        await _db.SaveChangesAsync(ct);

                        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("AlertCreated", new
                        {
                            alert.AlertId,
                            alert.Message,
                            alert.Severity,
                            alert.Source,
                            DoorName = door.Name,
                            CreatedAtVn = VietnamTime.Format(alert.CreatedAt)
                        }, ct);
                    }
                }
            }
            else if (door.SensorStatus == DoorSensorStatus.Closed)
            {
                var prefix = $"DOOR_OPEN_TOO_LONG:{door.DoorId}:";
                var openAlerts = await _db.Alerts
                    .Where(a => a.IncidentKey != null && a.IncidentKey.StartsWith(prefix) && !a.IsResolved)
                    .ToListAsync(ct);
                if (openAlerts.Count > 0)
                {
                    foreach (var a in openAlerts)
                    {
                        a.IsResolved = true;
                        a.ResolvedAtUtc = nowUtc;
                    }
                    await _db.SaveChangesAsync(ct);
                }
            }
        }
    }
}

