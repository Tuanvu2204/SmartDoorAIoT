using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "AdminOnly")]
public class SimulatorController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly DoorScopeService _doorScope;

    public SimulatorController(ApplicationDbContext db, IConfiguration config, DoorScopeService doorScope)
    {
        _db = db;
        _config = config;
        _doorScope = doorScope;
    }

    public async Task<IActionResult> Index()
    {
        var demoMode = _config.GetValue("SmartDoor:DemoMode", false);
        var primaryDoor = await _doorScope.GetPrimaryDoorAsync();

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

        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .ToListAsync();

        ViewBag.DemoMode = demoMode;
        ViewBag.PrimaryDoor = primaryDoor;
        ViewBag.PrimaryDevice = primaryDevice;
        ViewBag.Cards = cards;
        ViewBag.Users = users;
        return View();
    }
}

