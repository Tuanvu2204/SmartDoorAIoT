using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class DoorsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly DeviceService _devices;

    public DoorsController(ApplicationDbContext db, IConfiguration config, DeviceService devices)
    {
        _db = db;
        _config = config;
        _devices = devices;
    }

    private async Task<Door?> GetPrimaryDoorAsync()
    {
        return await _db.Doors
            .Include(d => d.Devices)
            .OrderBy(d => d.DoorId)
            .FirstOrDefaultAsync(d => d.Name == SeedData.PrimaryDoorName && d.Status == EntityStatus.Active)
            ?? await _db.Doors
                .Include(d => d.Devices)
                .OrderBy(d => d.DoorId)
                .FirstOrDefaultAsync(d => d.Status == EntityStatus.Active)
            ?? await _db.Doors
                .Include(d => d.Devices)
                .OrderBy(d => d.DoorId)
                .FirstOrDefaultAsync();
    }

    public async Task<IActionResult> Index()
    {
        var door = await GetPrimaryDoorAsync();
        var recentLogs = door == null
            ? new List<AccessLog>()
            : await _db.AccessLogs
                .AsNoTracking()
                .Include(l => l.User)
                .Where(l => l.DoorId == door.DoorId)
                .OrderByDescending(l => l.AccessTime)
                .ThenByDescending(l => l.LogId)
                .Take(5)
                .ToListAsync();

        ViewBag.RecentLogs = recentLogs;
        ViewBag.DemoMode = _config.GetValue("SmartDoor:DemoMode", false);
        return View(door);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus()
    {
        var door = await GetPrimaryDoorAsync();
        if (door == null)
        {
            TempData["Error"] = "Không tìm thấy cửa thông minh.";
            return RedirectToAction(nameof(Index));
        }

        door.Status = door.Status == EntityStatus.Active ? EntityStatus.Paused : EntityStatus.Active;
        await _db.SaveChangesAsync();
        TempData["Success"] = door.Status == EntityStatus.Active
            ? "Đã kích hoạt lại kiểm tra quyền của Cửa thông minh."
            : "Đã tạm ngưng kiểm tra quyền của Cửa thông minh.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateSensorStatus(string sensorStatus)
    {
        if (!_config.GetValue("SmartDoor:DemoMode", false))
        {
            TempData["Error"] = "Chế độ mô phỏng đang tắt.";
            return RedirectToAction(nameof(Index));
        }

        var door = await GetPrimaryDoorAsync();
        if (door == null)
        {
            TempData["Error"] = "Không tìm thấy cửa thông minh.";
            return RedirectToAction(nameof(Index));
        }

        if (sensorStatus != DoorSensorStatus.Open && sensorStatus != DoorSensorStatus.Closed && sensorStatus != DoorSensorStatus.Unknown)
        {
            TempData["Error"] = "Trạng thái cảm biến không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var simulatedDevice = door.Devices.FirstOrDefault(d => d.IsSimulated);
        if (simulatedDevice != null)
        {
            await _devices.RecordSensorDataAsync(
                simulatedDevice.DeviceId, null, null, null, sensorStatus, AccessSource.Simulator);
        }
        else
        {
            door.SensorStatus = sensorStatus;
            door.LastSensorUpdateUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        TempData["Success"] = $"Đã mô phỏng cảm biến Reed Switch: {DoorSensorStatus.ToVietnamese(sensorStatus)}.";
        return RedirectToAction(nameof(Index));
    }
}
