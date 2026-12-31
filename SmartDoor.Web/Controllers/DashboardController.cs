using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public DashboardController(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<IActionResult> Index(string range = "today")
    {
        var nowVn = VietnamTime.ToVietnam(DateTime.UtcNow);
        var startVn = range switch
        {
            "7d" => nowVn.Date.AddDays(-6),
            "30d" => nowVn.Date.AddDays(-29),
            _ => nowVn.Date
        };
        var startUtc = VietnamTime.FromVietnamToUtc(startVn);

        var logsQuery = _db.AccessLogs.AsNoTracking().Where(l => l.AccessTime >= startUtc);
        var totalScans = await logsQuery.CountAsync();
        var allowedScans = await logsQuery.CountAsync(l => l.Result == AccessResults.Allowed);
        var deniedScans = await logsQuery.CountAsync(l => l.Result == AccessResults.Denied);
        var openAlerts = await _db.Alerts.CountAsync(a => !a.IsResolved);
        var activeUsers = await _db.Users.CountAsync(u => u.Status == EntityStatus.Active);

        var recentLogs = await _db.AccessLogs
            .AsNoTracking()
            .Include(l => l.User)
            .Include(l => l.Door)
            .OrderByDescending(l => l.AccessTime)
            .ThenByDescending(l => l.LogId)
            .Take(10)
            .ToListAsync();

        var devices = await _db.Devices
            .AsNoTracking()
            .Include(d => d.Door)
            .OrderBy(d => d.DeviceId)
            .ToListAsync();

        var primaryDoor = await _db.Doors
            .AsNoTracking()
            .OrderBy(d => d.DoorId)
            .FirstOrDefaultAsync(d => d.Name == SmartDoor.Web.Data.SeedData.PrimaryDoorName && d.Status == EntityStatus.Active)
            ?? await _db.Doors.AsNoTracking().OrderBy(d => d.DoorId).FirstOrDefaultAsync();
        var cards = await _db.RfidCards.AsNoTracking().Include(c => c.User).OrderBy(c => c.CardUid).ToListAsync();

        // Biểu đồ theo ngày (giờ Việt Nam)
        var allRangeLogs = await logsQuery.Select(l => new { l.AccessTime, l.Result }).ToListAsync();
        var days = (nowVn.Date - startVn.Date).Days + 1;
        var chartLabels = new List<string>();
        var chartAllowed = new List<int>();
        var chartDenied = new List<int>();

        for (int i = 0; i < days; i++)
        {
            var d = startVn.Date.AddDays(i);
            chartLabels.Add(d.ToString("dd/MM"));
            var dayLogs = allRangeLogs.Where(l => VietnamTime.ToVietnam(l.AccessTime).Date == d);
            chartAllowed.Add(dayLogs.Count(l => l.Result == AccessResults.Allowed));
            chartDenied.Add(dayLogs.Count(l => l.Result == AccessResults.Denied));
        }

        ViewBag.Range = range;
        ViewBag.TotalScans = totalScans;
        ViewBag.AllowedScans = allowedScans;
        ViewBag.DeniedScans = deniedScans;
        ViewBag.OpenAlerts = openAlerts;
        ViewBag.ActiveUsers = activeUsers;
        ViewBag.RecentLogs = recentLogs;
        ViewBag.Devices = devices;
        ViewBag.PrimaryDoor = primaryDoor;
        ViewBag.PrimaryDevice = devices.FirstOrDefault();
        ViewBag.Cards = cards;
        ViewBag.ChartLabels = chartLabels;
        ViewBag.ChartAllowed = chartAllowed;
        ViewBag.ChartDenied = chartDenied;
        ViewBag.DemoMode = _config.GetValue("SmartDoor:DemoMode", false);

        return View();
    }
}

