using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Models.ViewModels;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public UsersController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? q = null, int page = 1)
    {
        const int pageSize = 10;
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Email.ToLower().Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(u => u.CreatedAtUtc)
            .ThenByDescending(u => u.UserId)
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserListItemViewModel
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                RoleName = u.UserRoles
                    .OrderBy(ur => ur.Role.RoleName)
                    .Select(ur => ur.Role.RoleName)
                    .FirstOrDefault() ?? RoleNames.Member,
                CardCount = u.RfidCards.Count(),
                Status = u.Status
            })
            .ToListAsync();

        ViewBag.Q = q;
        ViewBag.Page = Math.Max(1, page);
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        ViewBag.Roles = await _db.Roles.AsNoTracking().OrderBy(r => r.RoleName).ToListAsync();
        return View(items);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string fullName, string email, string password, string roleName)
    {
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email))
        {
            TempData["Error"] = "Vui lòng nhập họ tên và email.";
            return RedirectToAction(nameof(Index));
        }
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email))
        {
            TempData["Error"] = "Email này đã tồn tại trong hệ thống.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            TempData["Error"] = "Mật khẩu phải có ít nhất 6 ký tự.";
            return RedirectToAction(nameof(Index));
        }

        var user = new User
        {
            FullName = fullName,
            Email = email,
            Status = EntityStatus.Active,
            CreatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName)
                   ?? await _db.Roles.FirstAsync(r => r.RoleName == RoleNames.Member);
        _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã tạo người dùng {user.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int userId, string fullName, string email, string roleName)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
        {
            TempData["Error"] = "Không tìm thấy người dùng.";
            return RedirectToAction(nameof(Index));
        }

        email = (email ?? "").Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.UserId != userId && u.Email.ToLower() == email))
        {
            TempData["Error"] = "Email này đã được sử dụng bởi người dùng khác.";
            return RedirectToAction(nameof(Index));
        }

        user.FullName = (fullName ?? "").Trim();
        user.Email = email;

        var newRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName);
        if (newRole != null)
        {
            var isCurrentlyAdmin = user.UserRoles.Any(ur => ur.Role.RoleName == RoleNames.Admin);
            if (isCurrentlyAdmin && newRole.RoleName != RoleNames.Admin)
            {
                var activeAdmins = await _db.UserRoles.CountAsync(ur => ur.Role.RoleName == RoleNames.Admin && ur.User.Status == EntityStatus.Active);
                if (activeAdmins <= 1)
                {
                    TempData["Error"] = "Không thể hạ quyền quản trị viên hoạt động cuối cùng.";
                    return RedirectToAction(nameof(Index));
                }
            }
            _db.UserRoles.RemoveRange(user.UserRoles);
            _db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = newRole.RoleId });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật hồ sơ {user.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int userId)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
        {
            TempData["Error"] = "Không tìm thấy người dùng.";
            return RedirectToAction(nameof(Index));
        }

        if (user.Status == EntityStatus.Active)
        {
            var isAdmin = user.UserRoles.Any(ur => ur.Role.RoleName == RoleNames.Admin);
            if (isAdmin)
            {
                var activeAdmins = await _db.UserRoles.CountAsync(ur => ur.Role.RoleName == RoleNames.Admin && ur.User.Status == EntityStatus.Active);
                if (activeAdmins <= 1)
                {
                    TempData["Error"] = "Không thể khóa quản trị viên hoạt động cuối cùng.";
                    return RedirectToAction(nameof(Index));
                }
            }
            user.Status = EntityStatus.Locked;
            TempData["Success"] = $"Đã khóa hồ sơ {user.FullName}.";
        }
        else
        {
            user.Status = EntityStatus.Active;
            TempData["Success"] = $"Đã mở lại hồ sơ {user.FullName}.";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int userId)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.RfidCards)
            .Include(u => u.AccessPermissions)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
        {
            TempData["Error"] = "Không tìm thấy người dùng.";
            return RedirectToAction(nameof(Index));
        }

        var isAdmin = user.UserRoles.Any(ur => ur.Role.RoleName == RoleNames.Admin);
        if (isAdmin)
        {
            var activeAdmins = await _db.UserRoles.CountAsync(ur => ur.Role.RoleName == RoleNames.Admin && ur.User.Status == EntityStatus.Active);
            if (activeAdmins <= 1)
            {
                TempData["Error"] = "Không thể xóa quản trị viên hoạt động cuối cùng.";
                return RedirectToAction(nameof(Index));
            }
        }

        if (user.RfidCards.Count > 0 || user.AccessPermissions.Count > 0)
        {
            _db.AccessPermissions.RemoveRange(user.AccessPermissions);
            _db.RfidCards.RemoveRange(user.RfidCards);
        }

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã xóa người dùng {user.FullName} (lịch sử ra vào vẫn được giữ lại).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPin(int userId, string pin)
    {
        var trimmedPin = (pin ?? string.Empty).Trim();
        if (trimmedPin.Length < 4 || trimmedPin.Length > 8 || !trimmedPin.All(char.IsDigit))
        {
            TempData["Error"] = "Mã PIN phải gồm 4 đến 8 chữ số.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
        {
            TempData["Error"] = "Không tìm thấy người dùng.";
            return RedirectToAction(nameof(Index));
        }

        user.PinHash = _hasher.HashPassword(user, trimmedPin);
        user.PinFailedCount = 0;
        user.PinLockoutEndUtc = null;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã cập nhật mã PIN cho {user.FullName}.";
        return RedirectToAction(nameof(Index));
    }
}

