using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class AlertsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AlertsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? severity = null, string? status = null)
    {
        var query = _db.Alerts
            .AsNoTracking()
            .Include(a => a.Door)
            .Include(a => a.ResolvedByUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(severity))
        {
            query = query.Where(a => a.Severity == severity);
        }
        if (status == "open")
        {
            query = query.Where(a => !a.IsResolved);
        }
        else if (status == "resolved")
        {
            query = query.Where(a => a.IsResolved);
        }

        var items = await query.OrderByDescending(a => a.CreatedAt).ToListAsync();
        ViewBag.Severity = severity;
        ViewBag.Status = status;
        return View(items);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int alertId)
    {
        var alert = await _db.Alerts.FirstOrDefaultAsync(a => a.AlertId == alertId);
        if (alert == null)
        {
            TempData["Error"] = "Không tìm thấy cảnh báo.";
            return RedirectToAction(nameof(Index));
        }

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdStr, out var uid))
        {
            alert.ResolvedByUserId = uid;
        }
        alert.IsResolved = true;
        alert.ResolvedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã xác nhận xử lý cảnh báo.";
        return RedirectToAction(nameof(Index));
    }
}

