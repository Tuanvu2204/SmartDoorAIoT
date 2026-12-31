using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public AccountController(ApplicationDbContext db)
    {
        _db = db;
    }

    private async Task<bool> HasAnyAdminAsync()
    {
        return await _db.UserRoles
            .AnyAsync(ur => ur.Role.RoleName == RoleNames.Admin);
    }

    private bool IsLocalRequest()
    {
        var ip = HttpContext.Connection.RemoteIpAddress;
        if (ip == null) return true;
        return IPAddress.IsLoopback(ip);
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewBag.NeedsSetup = !await HasAnyAdminAsync();
        ViewBag.IsLocal = IsLocalRequest();
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        ViewBag.NeedsSetup = !await HasAnyAdminAsync();
        ViewBag.IsLocal = IsLocalRequest();
        ViewBag.ReturnUrl = returnUrl;

        var normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalizedEmail) || string.IsNullOrEmpty(password))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ email và mật khẩu.";
            return View();
        }

        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null)
        {
            ViewBag.Error = "Email hoặc mật khẩu không đúng.";
            return View();
        }

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > DateTime.UtcNow)
        {
            ViewBag.Error = "Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau.";
            return View();
        }

        if (user.Status != EntityStatus.Active)
        {
            ViewBag.Error = "Tài khoản này đã bị khóa. Vui lòng liên hệ quản trị viên.";
            return View();
        }

        var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verify == PasswordVerificationResult.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockoutEndUtc = DateTime.UtcNow.AddMinutes(5);
                user.FailedLoginCount = 0;
            }
            await _db.SaveChangesAsync();
            ViewBag.Error = "Email hoặc mật khẩu không đúng.";
            return View();
        }

        var roles = user.UserRoles.Select(ur => ur.Role.RoleName).ToList();
        if (!roles.Contains(RoleNames.Admin) && !roles.Contains(RoleNames.Viewer))
        {
            ViewBag.Error = "Tài khoản không có quyền truy cập website quản trị.";
            return View();
        }

        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        await _db.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email)
        };
        foreach (var r in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, r));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Setup()
    {
        if (await HasAnyAdminAsync())
        {
            return RedirectToAction(nameof(Login));
        }
        if (!IsLocalRequest())
        {
            return Forbid();
        }
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(string fullName, string email, string password, string confirmPassword)
    {
        if (await HasAnyAdminAsync())
        {
            return RedirectToAction(nameof(Login));
        }
        if (!IsLocalRequest())
        {
            return Forbid();
        }

        fullName = (fullName ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email))
        {
            ViewBag.Error = "Vui lòng nhập họ tên và email.";
            return View();
        }
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            ViewBag.Error = "Mật khẩu quản trị phải có ít nhất 8 ký tự.";
            return View();
        }
        if (password != confirmPassword)
        {
            ViewBag.Error = "Mật khẩu xác nhận không khớp.";
            return View();
        }
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email))
        {
            ViewBag.Error = "Email này đã được sử dụng trong hệ thống.";
            return View();
        }

        var adminRole = await _db.Roles.FirstAsync(r => r.RoleName == RoleNames.Admin);
        var admin = new User
        {
            FullName = fullName,
            Email = email,
            Status = EntityStatus.Active,
            CreatedAtUtc = DateTime.UtcNow
        };
        admin.PasswordHash = _hasher.HashPassword(admin, password);

        _db.Users.Add(admin);
        await _db.SaveChangesAsync();

        _db.UserRoles.Add(new UserRole { UserId = admin.UserId, RoleId = adminRole.RoleId });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã tạo tài khoản quản trị viên đầu tiên. Vui lòng đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}

