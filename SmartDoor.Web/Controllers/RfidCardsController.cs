using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class RfidCardsController : Controller
{
    private readonly ApplicationDbContext _db;

    public RfidCardsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var cards = await _db.RfidCards
            .AsNoTracking()
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        ViewBag.Users = await _db.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
        return View(cards);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int userId, string cardUid)
    {
        if (!RfidUidHelper.IsValid(cardUid, out var normalized, out var error))
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Index));
        }

        if (await _db.RfidCards.AnyAsync(c => c.CardUid == normalized))
        {
            TempData["Error"] = $"UID {normalized} đã tồn tại trong hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _db.Users.AnyAsync(u => u.UserId == userId))
        {
            TempData["Error"] = "Người dùng được chọn không tồn tại.";
            return RedirectToAction(nameof(Index));
        }

        _db.RfidCards.Add(new RfidCard
        {
            UserId = userId,
            CardUid = normalized,
            Status = EntityStatus.Active,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã đăng ký thẻ {normalized}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int cardId, string status)
    {
        var card = await _db.RfidCards.FirstOrDefaultAsync(c => c.CardId == cardId);
        if (card == null)
        {
            TempData["Error"] = "Không tìm thấy thẻ RFID.";
            return RedirectToAction(nameof(Index));
        }

        if (status != EntityStatus.Active && status != EntityStatus.Locked && status != EntityStatus.Revoked)
        {
            TempData["Error"] = "Trạng thái không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        card.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật trạng thái thẻ {card.CardUid} thành {status}.";
        return RedirectToAction(nameof(Index));
    }
}

