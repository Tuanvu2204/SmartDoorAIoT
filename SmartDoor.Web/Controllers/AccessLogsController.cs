using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers;

[Authorize(Policy = "ViewerOrAdmin")]
public class AccessLogsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly DoorScopeService _doorScope;

    public AccessLogsController(ApplicationDbContext db, DoorScopeService doorScope)
    {
        _db = db;
        _doorScope = doorScope;
    }

    private async Task<IQueryable<AccessLog>> BuildQueryAsync(DateTime? fromDate, DateTime? toDate, string? q, int? doorId, string? result, string? source)
    {
        var query = _db.AccessLogs
            .AsNoTracking()
            .Include(l => l.User)
            .Include(l => l.Door)
            .AsQueryable();

        var primaryDoorId = await _doorScope.GetPrimaryDoorIdAsync();
        if (doorId.HasValue && doorId.Value > 0)
        {
            query = query.Where(l => l.DoorId == doorId.Value);
        }
        else if (primaryDoorId.HasValue)
        {
            // Mặc định chỉ hiển thị nhật ký của Cửa thông minh hiện tại
            query = query.Where(l => l.DoorId == primaryDoorId.Value);
        }

        if (fromDate.HasValue)
        {
            var startUtc = VietnamTime.FromVietnamToUtc(fromDate.Value.Date);
            query = query.Where(l => l.AccessTime >= startUtc);
        }
        if (toDate.HasValue)
        {
            var endUtc = VietnamTime.FromVietnamToUtc(toDate.Value.Date.AddDays(1));
            query = query.Where(l => l.AccessTime < endUtc);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(l =>
                l.CardUidAtScan.ToLower().Contains(term) ||
                (l.User != null && l.User.FullName.ToLower().Contains(term)) ||
                l.Reason.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(result))
        {
            query = query.Where(l => l.Result == result);
        }
        if (!string.IsNullOrWhiteSpace(source))
        {
            query = query.Where(l => l.Source == source);
        }

        return query.OrderByDescending(l => l.AccessTime).ThenByDescending(l => l.LogId);
    }

    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? q, int? doorId, string? result, string? source, int page = 1)
    {
        const int pageSize = 15;
        var query = await BuildQueryAsync(fromDate, toDate, q, doorId, result, source);
        var total = await query.CountAsync();
        var items = await query
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Doors = await _db.Doors.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Q = q;
        ViewBag.DoorId = doorId;
        ViewBag.Result = result;
        ViewBag.Source = source;
        ViewBag.Page = Math.Max(1, page);
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        ViewBag.TotalCount = total;

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(DateTime? fromDate, DateTime? toDate, string? q, int? doorId, string? result, string? source)
    {
        var query = await BuildQueryAsync(fromDate, toDate, q, doorId, result, source);
        var items = await query.Take(5000).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("LogId,ThoiGian(VN),NguoiDung,CardUid,Cua,PhuongThuc,Nguon,KetQua,LyDo,RequestId");
        foreach (var l in items)
        {
            sb.Append(l.LogId).Append(',')
              .Append(CsvHelper.Escape(VietnamTime.Format(l.AccessTime))).Append(',')
              .Append(CsvHelper.Escape(l.User?.FullName ?? "Khách / Thẻ lạ")).Append(',')
              .Append(CsvHelper.Escape(l.CardUidAtScan)).Append(',')
              .Append(CsvHelper.Escape(l.Door.Name)).Append(',')
              .Append(CsvHelper.Escape(l.AuthMethod)).Append(',')
              .Append(CsvHelper.Escape(AccessSource.ToVietnamese(l.Source))).Append(',')
              .Append(CsvHelper.Escape(AccessResults.ToVietnamese(l.Result))).Append(',')
              .Append(CsvHelper.Escape(l.Reason)).Append(',')
              .Append(CsvHelper.Escape(l.RequestId))
              .AppendLine();
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"lich-su-ra-vao-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }
}

