using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "AdminOnly")]
public class SimulatorController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public SimulatorController(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<IActionResult> Index()
    {
        var demoMode = _config.GetValue("SmartDoor:DemoMode", false);
        var primaryDoor = await _db.Doors
            .AsNoTracking()
            .OrderBy(d => d.DoorId)
            .FirstOrDefaultAsync(d => d.Name == SeedData.PrimaryDoorName && d.Status == EntityStatus.Active)
            ?? await _db.Doors.AsNoTracking().OrderBy(d => d.DoorId).FirstOrDefaultAsync();

        var primaryDevice = primaryDoor == null
            ? null
            : await _db.Devices.AsNoTracking()
                .OrderBy(d => d.DeviceId)
                .FirstOrDefaultAsync(d => d.DoorId == primaryDoor.DoorId);

        var cards = await _db.RfidCards
            .AsNoTracking()
            .Include(c => c.User)
            .OrderBy(c => c.CardUid)
            .ToListAsync();

        ViewBag.DemoMode = demoMode;
        ViewBag.PrimaryDoor = primaryDoor;
        ViewBag.PrimaryDevice = primaryDevice;
        ViewBag.Cards = cards;
        return View();
    }
}

