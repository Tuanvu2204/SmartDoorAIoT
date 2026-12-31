using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class PermissionsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly DoorScopeService _doorScope;

    public PermissionsController(ApplicationDbContext db, DoorScopeService doorScope)
    {
        _db = db;
        _doorScope = doorScope;
    }

    private Task<Door?> GetPrimaryDoorAsync() => _doorScope.GetPrimaryDoorAsync();

    public async Task<IActionResult> Index()
    {
        var primaryDoor = await GetPrimaryDoorAsync();
        var items = await _db.AccessPermissions
            .AsNoTracking()
            .Include(p => p.User)
            .Include(p => p.Door)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ThenByDescending(p => p.PermissionId)
            .ToListAsync();

        ViewBag.Users = await _db.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
        ViewBag.PrimaryDoor = primaryDoor;
        ViewBag.NowUtc = DateTime.UtcNow;
        return View(items);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int userId, DateTime validFromVn, DateTime validToVn)
    {
        if (validToVn <= validFromVn)
        {
            TempData["Error"] = "Thời gian kết thúc phải lớn hơn thời gian bắt đầu.";
            return RedirectToAction(nameof(Index));
        }

        var primaryDoor = await GetPrimaryDoorAsync();
        if (primaryDoor == null)
        {
            TempData["Error"] = "Chưa có Cửa thông minh trong hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _db.Users.AnyAsync(u => u.UserId == userId))
        {
            TempData["Error"] = "Người dùng được chọn không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var fromUtc = VietnamTime.FromVietnamToUtc(validFromVn);
        var toUtc = VietnamTime.FromVietnamToUtc(validToVn);

        // Ngăn cấp quyền trùng cho cùng người, cửa và khung thời gian còn hiệu lực
        var hasOverlap = await _db.AccessPermissions.AnyAsync(p =>
            p.UserId == userId &&
            p.DoorId == primaryDoor.DoorId &&
            p.IsActive &&
            p.ValidFrom < toUtc &&
            p.ValidTo > fromUtc);
        if (hasOverlap)
        {
            TempData["Error"] = "Người dùng đã có quyền đang hoạt động trùng khung thời gian tại cửa này.";
            return RedirectToAction(nameof(Index));
        }

        var perm = new AccessPermission
        {
            UserId = userId,
            DoorId = primaryDoor.DoorId,
            ValidFrom = fromUtc,
            ValidTo = toUtc,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        _db.AccessPermissions.Add(perm);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã cấp quyền ra vào {primaryDoor.Name}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int permissionId)
    {
        var perm = await _db.AccessPermissions.FirstOrDefaultAsync(p => p.PermissionId == permissionId);
        if (perm == null)
        {
            TempData["Error"] = "Không tìm thấy quyền truy cập.";
            return RedirectToAction(nameof(Index));
        }

        perm.IsActive = false;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã thu hồi quyền truy cập.";
        return RedirectToAction(nameof(Index));
    }
}
