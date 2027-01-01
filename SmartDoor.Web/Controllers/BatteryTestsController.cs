using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class BatteryTestsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly BatteryService _battery;
    private readonly DoorScopeService _doorScope;

    public BatteryTestsController(ApplicationDbContext db, BatteryService battery, DoorScopeService doorScope)
    {
        _db = db;
        _battery = battery;
        _doorScope = doorScope;
    }

    /// <summary>Danh sách các phiên kiểm tra pin.</summary>
    public async Task<IActionResult> Index(int? pageNumber = null, string? statusFilter = null)
    {
        pageNumber ??= 1;
        const int pageSize = 20;

        var primaryDoorId = await _doorScope.GetPrimaryDoorIdAsync() ?? -1;
        var primaryDevice = await _db.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DoorId == primaryDoorId && d.IsSimulated);

        if (primaryDevice == null)
        {
            ViewBag.Message = "Không tìm thấy thiết bị mô phỏng cho cửa chính.";
            return View(new List<BatteryTest>());
        }

        var (tests, total) = await _battery.GetTestsAsync(
            primaryDevice.DeviceId, (int)pageNumber, pageSize, statusFilter);

        ViewBag.PageNumber = pageNumber;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.StatusFilter = statusFilter;
        ViewBag.Statuses = new[]
        {
            BatteryTestStatus.NotStarted,
            BatteryTestStatus.Running,
            BatteryTestStatus.Paused,
            BatteryTestStatus.Completed,
            BatteryTestStatus.Stopped,
            BatteryTestStatus.Failed
        };

        return View(tests);
    }

    /// <summary>Trang chi tiết một phiên kiểm tra.</summary>
    public async Task<IActionResult> Detail(int id)
    {
        var test = await _db.BatteryTests
            .Include(t => t.Device)
            .Include(t => t.Door)
            .Include(t => t.CreatedByUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.BatteryTestId == id);

        if (test == null)
        {
            return NotFound();
        }

        var readings = await _battery.GetReadingsAsync(id);
        ViewBag.Readings = readings;
        ViewBag.CapacityRatio = _battery.CalculateCapacityRatio(test);

        return View(test);
    }

    /// <summary>Trang tạo phiên kiểm tra mới.</summary>
    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create()
    {
        var primaryDoorId = await _doorScope.GetPrimaryDoorIdAsync() ?? -1;
        var primaryDevice = await _db.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DoorId == primaryDoorId && d.IsSimulated);

        if (primaryDevice == null)
        {
            TempData["Error"] = "Không tìm thấy thiết bị mô phỏng cho cửa chính.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.DeviceId = primaryDevice.DeviceId;
        ViewBag.DoorId = primaryDoorId;
        return View();
    }

    /// <summary>Xử lý tạo phiên kiểm tra mới.</summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] string batteryName, [FromForm] int ratedCapacitymAh)
    {
        if (string.IsNullOrWhiteSpace(batteryName))
        {
            TempData["Error"] = "Tên viên pin không được để trống.";
            return RedirectToAction(nameof(Index));
        }

        if (ratedCapacitymAh <= 0)
        {
            TempData["Error"] = "Dung lượng danh định phải lớn hơn 0.";
            return RedirectToAction(nameof(Index));
        }

        var primaryDoorId = await _doorScope.GetPrimaryDoorIdAsync() ?? -1;
        var primaryDevice = await _db.Devices
            .FirstOrDefaultAsync(d => d.DoorId == primaryDoorId && d.IsSimulated);

        if (primaryDevice == null)
        {
            TempData["Error"] = "Không tìm thấy thiết bị mô phỏng cho cửa chính.";
            return RedirectToAction(nameof(Index));
        }

        var userId = User.FindFirst("UserId")?.Value;
        int? createdByUserId = int.TryParse(userId, out var uid) ? uid : null;

        var test = await _battery.CreateBatteryTestAsync(
            primaryDevice.DeviceId, primaryDoorId, batteryName, ratedCapacitymAh,
            createdByUserId, DataSourceType.Manual);

        TempData["Success"] = $"Đã tạo phiên kiểm tra pin: {batteryName}";
        return RedirectToAction(nameof(Detail), new { id = test.BatteryTestId });
    }

    /// <summary>Cập nhật trạng thái phiên kiểm tra.</summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string newStatus)
    {
        if (!IsValidStatus(newStatus))
        {
            return BadRequest(new { error = "Trạng thái không hợp lệ." });
        }

        var test = await _battery.UpdateStatusAsync(id, newStatus);
        if (test == null) return NotFound();

        TempData["Success"] = $"Cập nhật trạng thái: {BatteryTestStatus.ToVietnamese(newStatus)}";
        return RedirectToAction(nameof(Detail), new { id });
    }

    /// <summary>Cập nhật kết quả cuối cùng của phiên kiểm tra.</summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateResult(int id, [FromForm] int? measuredCapacitymAh,
        [FromForm] double? voltageV, [FromForm] double? dischargeCurrentA, 
        [FromForm] double? cutoffVoltageV, [FromForm] double? dischargedCapacitymAh)
    {
        if (measuredCapacitymAh < 0)
        {
            TempData["Error"] = "Dung lượng đo được không được âm.";
            return RedirectToAction(nameof(Detail), new { id });
        }

        var test = await _battery.UpdateFinalResultAsync(
            id, measuredCapacitymAh, voltageV, dischargeCurrentA, cutoffVoltageV, dischargedCapacitymAh);

        if (test == null) return NotFound();

        TempData["Success"] = "Cập nhật kết quả kiểm tra thành công.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    /// <summary>Xuất CSV danh sách phiên kiểm tra.</summary>
    [HttpGet]
    public async Task<IActionResult> ExportCsv()
    {
        var primaryDoorId = await _doorScope.GetPrimaryDoorIdAsync() ?? -1;
        var primaryDevice = await _db.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DoorId == primaryDoorId && d.IsSimulated);

        if (primaryDevice == null)
        {
            return NotFound();
        }

        var tests = await _db.BatteryTests
            .AsNoTracking()
            .Where(t => t.DeviceId == primaryDevice.DeviceId)
            .OrderByDescending(t => t.RecordedAtUtc)
            .ToListAsync();

        var csv = "Tên pin,Dung lượng danh định (mAh),Dung lượng đo được (mAh),Điện áp (V),Dòng điện (A),Trạng thái,Nguồn dữ liệu,Thời gian ghi\n";
        foreach (var t in tests)
        {
            csv += $"\"{t.BatteryName}\",{t.RatedCapacitymAh},{t.MeasuredCapacitymAh ?? 0},{t.VoltageV ?? 0:F2},{t.DischargeCurrentA ?? 0:F2},{BatteryTestStatus.ToVietnamese(t.Status)},{DataSourceType.ToVietnamese(t.DataSource)},{VietnamTime.Format(t.RecordedAtUtc)}\n";
        }

        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"battery-tests-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
    }

    private static bool IsValidStatus(string status)
    {
        return status == BatteryTestStatus.NotStarted ||
               status == BatteryTestStatus.Running ||
               status == BatteryTestStatus.Paused ||
               status == BatteryTestStatus.Completed ||
               status == BatteryTestStatus.Stopped ||
               status == BatteryTestStatus.Failed;
    }
}
