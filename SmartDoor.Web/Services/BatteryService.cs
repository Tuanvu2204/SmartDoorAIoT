using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Services;

public class BatteryService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<SmartDoorHub> _hub;
    private readonly AlertService _alerts;

    public BatteryService(ApplicationDbContext db, IHubContext<SmartDoorHub> hub, AlertService alerts)
    {
        _db = db;
        _hub = hub;
        _alerts = alerts;
    }

    /// <summary>Tạo phiên kiểm tra pin mới.</summary>
    public async Task<BatteryTest> CreateBatteryTestAsync(
        int deviceId, int doorId, string batteryName, int ratedCapacitymAh,
        int? createdByUserId = null, string dataSource = DataSourceType.Manual,
        CancellationToken ct = default)
    {
        var test = new BatteryTest
        {
            DeviceId = deviceId,
            DoorId = doorId,
            BatteryName = batteryName,
            RatedCapacitymAh = ratedCapacitymAh,
            Status = BatteryTestStatus.NotStarted,
            DataSource = dataSource,
            CreatedByUserId = createdByUserId,
            RecordedAtUtc = DateTime.UtcNow,
            StartTime = null,
            EndTime = null
        };

        _db.BatteryTests.Add(test);
        await _db.SaveChangesAsync(ct);

        return test;
    }

    /// <summary>Cập nhật trạng thái phiên kiểm tra.</summary>
    public async Task<BatteryTest?> UpdateStatusAsync(
        int batteryTestId, string newStatus, CancellationToken ct = default)
    {
        var test = await _db.BatteryTests
            .Include(t => t.Device)
            .Include(t => t.Door)
            .FirstOrDefaultAsync(t => t.BatteryTestId == batteryTestId, ct);

        if (test == null) return null;

        var now = DateTime.UtcNow;
        var oldStatus = test.Status;

        test.Status = newStatus;

        if (newStatus == BatteryTestStatus.Running && !test.StartTime.HasValue)
        {
            test.StartTime = now;
        }

        if ((newStatus == BatteryTestStatus.Completed || newStatus == BatteryTestStatus.Stopped) && !test.EndTime.HasValue)
        {
            test.EndTime = now;
        }

        await _db.SaveChangesAsync(ct);

        // Phát sự kiện SignalR
        await _hub.Clients.Group(SmartDoorHub.DashboardGroup).SendAsync("BatteryTestStatusChanged", new
        {
            test.BatteryTestId,
            test.BatteryName,
            test.Status,
            StatusText = BatteryTestStatus.ToVietnamese(test.Status),
            test.StartTime,
            test.EndTime,
            test.RecordedAtUtc
        }, ct);

        return test;
    }

    /// <summary>Thêm điểm dữ liệu vào phiên kiểm tra.</summary>
    public async Task<BatteryReading> AddReadingAsync(
        int batteryTestId, double? voltageV, double? dischargeCurrentA,
        double? accumulatedCapacitymAh, string source = DataSourceType.Manual,
        CancellationToken ct = default)
    {
        var test = await _db.BatteryTests
            .Include(t => t.Device)
            .FirstOrDefaultAsync(t => t.BatteryTestId == batteryTestId, ct);

        if (test == null)
            throw new InvalidOperationException("Phiên kiểm tra pin không tồn tại.");

        var reading = new BatteryReading
        {
            BatteryTestId = batteryTestId,
            DeviceId = test.DeviceId,
            VoltageV = voltageV,
            DischargeCurrentA = dischargeCurrentA,
            AccumulatedCapacitymAh = accumulatedCapacitymAh,
            Source = source,
            RecordedAtUtc = DateTime.UtcNow
        };

        _db.BatteryReadings.Add(reading);
        await _db.SaveChangesAsync(ct);

        return reading;
    }

    /// <summary>Cập nhật dữ liệu hoàn thành của phiên kiểm tra.</summary>
    public async Task<BatteryTest?> UpdateFinalResultAsync(
        int batteryTestId, int? measuredCapacitymAh, double? voltageV,
        double? dischargeCurrentA, double? cutoffVoltageV, double? dischargedCapacitymAh,
        string? errorCode = null, string? errorMessage = null, CancellationToken ct = default)
    {
        var test = await _db.BatteryTests.FirstOrDefaultAsync(t => t.BatteryTestId == batteryTestId, ct);
        if (test == null) return null;

        test.MeasuredCapacitymAh = measuredCapacitymAh;
        test.VoltageV = voltageV;
        test.DischargeCurrentA = dischargeCurrentA;
        test.CutoffVoltageV = cutoffVoltageV;
        test.DischargedCapacitymAh = dischargedCapacitymAh;
        test.ErrorCode = errorCode;
        test.ErrorMessage = errorMessage;

        if (!string.IsNullOrEmpty(errorCode))
        {
            test.Status = BatteryTestStatus.Failed;
        }

        await _db.SaveChangesAsync(ct);

        // Kiểm tra cảnh báo
        await CheckBatteryAlertsAsync(test, null, ct);

        return test;
    }

    /// <summary>Tính tỷ lệ dung lượng (%). Chỉ tính khi phiên đã hoàn thành và RatedCapacitymAh > 0.</summary>
    public double? CalculateCapacityRatio(BatteryTest test)
    {
        if (test.Status != BatteryTestStatus.Completed && test.Status != BatteryTestStatus.Stopped)
            return null;

        if (test.RatedCapacitymAh <= 0 || !test.MeasuredCapacitymAh.HasValue)
            return null;

        if (test.MeasuredCapacitymAh < 0)
            return null;

        return (test.MeasuredCapacitymAh.Value / (double)test.RatedCapacitymAh) * 100.0;
    }

    /// <summary>Chống gửi trùng dữ liệu bằng RequestId.</summary>
    public async Task<bool> IsRequestIdDuplicateAsync(string requestId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(requestId)) return false;

        return await _db.BatteryReadings.AsNoTracking()
            .AnyAsync(r => r.Source == DataSourceType.Device && EF.Functions.Like(r.RecordedAtUtc.ToString(), requestId), ct);
    }

    private async Task CheckBatteryAlertsAsync(BatteryTest test, DateTime? nowUtc = null, CancellationToken ct = default)
    {
        nowUtc ??= DateTime.UtcNow;

        // Cảnh báo: Phiên kiểm tra lỗi
        if (test.Status == BatteryTestStatus.Failed)
        {
            var incidentKey = $"BATTERY_TEST_FAILED:{test.BatteryTestId}";
            var exists = await _db.Alerts.AnyAsync(a => a.IncidentKey == incidentKey && !a.IsResolved, ct);
            if (!exists)
            {
                var alert = new Alert
                {
                    DoorId = test.DoorId,
                    Type = AlertTypes.BatteryTestFailed,
                    Severity = AlertSeverities.High,
                    Source = test.DataSource,
                    Message = $"Phiên kiểm tra pin {test.BatteryName} thất bại: {test.ErrorMessage ?? test.ErrorCode ?? "Lỗi không xác định"}",
                    CreatedAt = nowUtc.Value,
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
                    BatteryName = test.BatteryName,
                    CreatedAtVn = VietnamTime.Format(alert.CreatedAt)
                }, ct);
            }
        }
    }

    /// <summary>Lấy phiên kiểm tra gần nhất cho một thiết bị.</summary>
    public async Task<BatteryTest?> GetLatestTestAsync(int deviceId, CancellationToken ct = default)
    {
        return await _db.BatteryTests
            .AsNoTracking()
            .Where(t => t.DeviceId == deviceId)
            .OrderByDescending(t => t.RecordedAtUtc)
            .ThenByDescending(t => t.BatteryTestId)
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>Lấy tất cả phiên kiểm tra cho một thiết bị với phân trang.</summary>
    public async Task<(List<BatteryTest> Tests, int Total)> GetTestsAsync(
        int deviceId, int pageNumber = 1, int pageSize = 20,
        string? statusFilter = null, CancellationToken ct = default)
    {
        var query = _db.BatteryTests.AsNoTracking()
            .Where(t => t.DeviceId == deviceId);

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            query = query.Where(t => t.Status == statusFilter);
        }

        var total = await query.CountAsync(ct);
        var tests = await query
            .OrderByDescending(t => t.RecordedAtUtc)
            .ThenByDescending(t => t.BatteryTestId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (tests, total);
    }

    /// <summary>Lấy tất cả bản ghi dữ liệu của một phiên kiểm tra.</summary>
    public async Task<List<BatteryReading>> GetReadingsAsync(int batteryTestId, CancellationToken ct = default)
    {
        return await _db.BatteryReadings
            .AsNoTracking()
            .Where(r => r.BatteryTestId == batteryTestId)
            .OrderBy(r => r.RecordedAtUtc)
            .ToListAsync(ct);
    }
}
