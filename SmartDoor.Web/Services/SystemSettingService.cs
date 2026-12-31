using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SmartDoor.Web.Data;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Services;

public class SystemSettingService
{
    private const string CacheKey = "SmartDoor:SystemSetting:Current";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;

    public SystemSettingService(ApplicationDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<SystemSetting> GetCurrentAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out SystemSetting? cached) && cached != null)
        {
            return cached;
        }

        var setting = await _db.SystemSettings
            .AsNoTracking()
            .OrderBy(s => s.SettingId)
            .FirstOrDefaultAsync(ct)
            ?? new SystemSetting();

        _cache.Set(CacheKey, setting, CacheDuration);
        return setting;
    }

    public SystemSetting GetCurrent()
    {
        if (_cache.TryGetValue(CacheKey, out SystemSetting? cached) && cached != null)
        {
            return cached;
        }

        var setting = _db.SystemSettings
            .AsNoTracking()
            .OrderBy(s => s.SettingId)
            .FirstOrDefault()
            ?? new SystemSetting();

        _cache.Set(CacheKey, setting, CacheDuration);
        return setting;
    }

    public void Invalidate()
    {
        _cache.Remove(CacheKey);
    }
}

