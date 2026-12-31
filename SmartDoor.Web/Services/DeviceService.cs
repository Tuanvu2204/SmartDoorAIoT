using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Services;

public class DeviceService
{
    private readonly ApplicationDbContext _db;
    private readonly AlertService _alerts;
    private readonly IHubContext<SmartDoorHub> _hub;
    private readonly SystemSettingService _settings;

    public DeviceService(ApplicationDbContext db, AlertService alerts, IHubContext<SmartDoorHub> hub, SystemSettingService settings)
    {
        _db = db;
        _alerts = alerts;
        _hub = hub;
        _settings = settings;
    }

    public async Task<Device?> RecordHeartbeatAsync(int deviceId, int? rssi, bool requireSimulated, CancellationToken ct = default)
    {
        var device = await _db.Devices.Include(d => d.Door).FirstOrDefaultAsync(d => d.DeviceId == deviceId, ct);
        if (device == null) return null;
        if (requireSimulated && !device.IsSimulated) return null;

        var nowUtc = DateTime.UtcNow;
        var wasOffline = device.Status == DeviceConnectionStatus.Offline;

        device.LastSeen = nowUtc;
        device.Status = DeviceConnectionStatus.Online;
        device.SignalCount++;
        if (rssi.HasValue) device.LastRssi = rssi;

        await _db.SaveChangesAsync(ct);

        if (wasOffline)
        {
            await _alerts.ResolveDeviceOfflineAlertAsync(device, nowUtc, ct);
        }

        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("DeviceUpdated", new
        {
            device.DeviceId,
            device.DeviceName,
            device.DeviceCode,
            device.Status,
            StatusText = DeviceConnectionStatus.ToVietnamese(device.Status),
            LastSeenVn = VietnamTime.Format(device.LastSeen),
            device.SignalCount,
            device.LastRssi
        }, ct);

        return device;
    }

    public async Task<Device?> RecordSensorDataAsync(int deviceId, double? temperature, double? humidity, double? distanceCm, string? doorStatus, string source, CancellationToken ct = default)
    {
        var device = await _db.Devices.Include(d => d.Door).FirstOrDefaultAsync(d => d.DeviceId == deviceId, ct);
        if (device == null) return null;

        var nowUtc = DateTime.UtcNow;
        if (temperature.HasValue) device.LastTemperature = temperature;
        if (humidity.HasValue) device.LastHumidity = humidity;
        if (distanceCm.HasValue) device.LastDistanceCm = distanceCm;

        if (!string.IsNullOrWhiteSpace(doorStatus) &&
            (doorStatus == DoorSensorStatus.Open || doorStatus == DoorSensorStatus.Closed || doorStatus == DoorSensorStatus.Unknown))
        {
            device.Door.SensorStatus = doorStatus;
            device.Door.LastSensorUpdateUtc = nowUtc;
        }

        _db.SensorReadings.Add(new SensorReading
        {
            DeviceId = device.DeviceId,
            Temperature = temperature,
            Humidity = humidity,
            DistanceCm = distanceCm,
            DoorStatus = doorStatus,
            Source = source,
            RecordedAt = nowUtc
        });

        await _db.SaveChangesAsync(ct);

        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("DeviceUpdated", new
        {
            device.DeviceId,
            device.DeviceName,
            device.DeviceCode,
            device.Status,
            StatusText = DeviceConnectionStatus.ToVietnamese(device.Status),
            LastSeenVn = VietnamTime.Format(device.LastSeen),
            device.SignalCount,
            device.LastRssi,
            device.LastTemperature,
            device.LastHumidity,
            device.LastDistanceCm,
            DoorSensorStatus = device.Door.SensorStatus,
            DoorSensorText = DoorSensorStatus.ToVietnamese(device.Door.SensorStatus)
        }, ct);

        return device;
    }

    public Task<Device?> RecordSensorDataAsync(int deviceId, double? temperature, double? humidity, string? doorStatus, string source, CancellationToken ct = default)
        => RecordSensorDataAsync(deviceId, temperature, humidity, null, doorStatus, source, ct);

    public async Task RefreshOfflineDevicesAsync(CancellationToken ct = default)
    {
        var setting = await _settings.GetCurrentAsync(ct);
        var thresholdSec = setting.OfflineThresholdSeconds;
        if (thresholdSec < 5) thresholdSec = 5;

        var nowUtc = DateTime.UtcNow;
        var cutoff = nowUtc.AddSeconds(-thresholdSec);

        var onlineDevices = await _db.Devices
            .Where(d => d.Status == DeviceConnectionStatus.Online && d.LastSeen.HasValue && d.LastSeen.Value < cutoff)
            .ToListAsync(ct);

        if (onlineDevices.Count == 0) return;

        foreach (var d in onlineDevices)
        {
            d.Status = DeviceConnectionStatus.Offline;
            await _alerts.CreateDeviceOfflineAlertAsync(d, nowUtc, ct);
        }

        await _db.SaveChangesAsync(ct);

        foreach (var d in onlineDevices)
        {
            await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("DeviceUpdated", new
            {
                d.DeviceId,
                d.DeviceName,
                d.DeviceCode,
                d.Status,
                StatusText = DeviceConnectionStatus.ToVietnamese(d.Status),
                LastSeenVn = VietnamTime.Format(d.LastSeen),
                d.SignalCount,
                d.LastRssi
            }, ct);
        }
    }
}

