using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class DevicesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly DeviceService _devices;
    private readonly IConfiguration _config;

    public DevicesController(ApplicationDbContext db, DeviceService devices, IConfiguration config)
    {
        _db = db;
        _devices = devices;
        _config = config;
    }

    public async Task<IActionResult> Index()
    {
        await _devices.RefreshOfflineDevicesAsync();
        var items = await _db.Devices
            .AsNoTracking()
            .Include(d => d.Door)
            .OrderBy(d => d.DeviceId)
            .ToListAsync();

        ViewBag.Doors = await _db.Doors.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
        ViewBag.DemoMode = _config.GetValue("SmartDoor:DemoMode", false);
        return View(items);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateHeartbeat(int deviceId)
    {
        if (!_config.GetValue("SmartDoor:DemoMode", false))
        {
            return Forbid();
        }
        var rssi = Random.Shared.Next(-72, -38);
        var updated = await _devices.RecordHeartbeatAsync(deviceId, rssi, requireSimulated: true);
        if (updated == null) return BadRequest(new { error = "Chỉ hỗ trợ heartbeat mô phỏng cho thiết bị thử nghiệm." });
        return Json(new
        {
            ok = true,
            status = DeviceConnectionStatus.ToVietnamese(updated.Status),
            lastSeenVn = VietnamTime.Format(updated.LastSeen),
            signalCount = updated.SignalCount,
            rssi = updated.LastRssi
        });
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateSensor(int deviceId, double? temperature, double? humidity, double? distanceCm, string? doorStatus)
    {
        if (!_config.GetValue("SmartDoor:DemoMode", false))
        {
            TempData["Error"] = "Chế độ mô phỏng đang tắt.";
            return RedirectToAction(nameof(Index));
        }

        if (distanceCm is < 0 or > 500)
        {
            TempData["Error"] = "Khoảng cách HC-SR04 không hợp lệ (0–500 cm).";
            return RedirectToAction(nameof(Index));
        }

        var device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceId == deviceId && d.IsSimulated);
        if (device == null)
        {
            TempData["Error"] = "Không tìm thấy thiết bị mô phỏng.";
            return RedirectToAction(nameof(Index));
        }

        await _devices.RecordSensorDataAsync(deviceId, temperature, humidity, distanceCm, doorStatus, AccessSource.Simulator);
        TempData["Success"] = "Đã cập nhật dữ liệu cảm biến mô phỏng.";
        return RedirectToAction(nameof(Index));
    }
}

