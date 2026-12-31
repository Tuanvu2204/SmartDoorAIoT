using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Services;

public class DoorScopeService
{
    private readonly ApplicationDbContext _db;

    public DoorScopeService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Door?> GetPrimaryDoorAsync(CancellationToken ct = default)
    {
        var setting = await _db.SystemSettings.AsNoTracking().OrderBy(s => s.SettingId).FirstOrDefaultAsync(ct);
        if (setting?.PrimaryDoorId is int primaryId && primaryId > 0)
        {
            return await _db.Doors.FirstOrDefaultAsync(d => d.DoorId == primaryId, ct);
        }

        // Fallback theo tên cửa chính nhưng KHÔNG lọc Status == Active và KHÔNG lấy cửa bất kỳ
        return await _db.Doors
            .OrderBy(d => d.DoorId)
            .FirstOrDefaultAsync(d => d.Name == SeedData.PrimaryDoorName, ct);
    }

    public async Task<int?> GetPrimaryDoorIdAsync(CancellationToken ct = default)
    {
        var door = await GetPrimaryDoorAsync(ct);
        return door?.DoorId;
    }
}

