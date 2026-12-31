using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class SettingsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly SystemSettingService _settings;
    private readonly PasswordHasher<User> _hasher = new();

    public SettingsController(ApplicationDbContext db, IConfiguration config, SystemSettingService settings)
    {
        _db = db;
        _config = config;
        _settings = settings;
    }

    public async Task<IActionResult> Index()
    {
        var setting = await _settings.GetCurrentAsync();
        ViewBag.Provider = _config["DatabaseProvider"] ?? "SqlServer";
        ViewBag.DemoMode = _config.GetValue("SmartDoor:DemoMode", false);
        return View(setting);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string systemName, int offlineThresholdSeconds, int consecutiveDeniedThreshold, bool showSampleData)
    {
        var setting = await _db.SystemSettings.OrderBy(s => s.SettingId).FirstOrDefaultAsync();
        if (setting == null)
        {
            setting = new SystemSetting();
            _db.SystemSettings.Add(setting);
        }

        setting.SystemName = string.IsNullOrWhiteSpace(systemName) ? "SMART DOOR AIoT" : systemName.Trim();
        setting.OfflineThresholdSeconds = Math.Clamp(offlineThresholdSeconds, 5, 600);
        setting.ConsecutiveDeniedThreshold = Math.Clamp(consecutiveDeniedThreshold, 1, 20);
        setting.ShowSampleData = showSampleData;
        setting.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        _settings.Invalidate();
        TempData["Success"] = "Đã lưu cấu hình hệ thống.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
        {
            TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
            return RedirectToAction(nameof(Index));
        }
        if (newPassword != confirmPassword)
        {
            TempData["Error"] = "Mật khẩu xác nhận không khớp.";
            return RedirectToAction(nameof(Index));
        }

        var uidStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(uidStr, out var uid))
        {
            return Forbid();
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == uid);
        if (user == null)
        {
            return NotFound();
        }

        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword ?? "") == PasswordVerificationResult.Failed)
        {
            TempData["Error"] = "Mật khẩu hiện tại không đúng.";
            return RedirectToAction(nameof(Index));
        }

        user.PasswordHash = _hasher.HashPassword(user, newPassword);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã đổi mật khẩu thành công.";
        return RedirectToAction(nameof(Index));
    }
}

