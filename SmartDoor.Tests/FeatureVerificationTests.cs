using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Tests;

public class FeatureVerificationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public FeatureVerificationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;
        using var db = new ApplicationDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Pin_Valid_IsAllowed_And_FiveWrongAttempts_LocksOut()
    {
        using var db = new ApplicationDbContext(_options);
        var hasher = new PasswordHasher<User>();
        var door = new Door { Name = SeedData.PrimaryDoorName, Status = EntityStatus.Active, SensorStatus = DoorSensorStatus.Closed };
        db.Doors.Add(door);
        await db.SaveChangesAsync();

        var user = new User { FullName = "Người dùng thử", Email = "pin.test@vdk.local", PasswordHash = "x", Status = EntityStatus.Active };
        user.PinHash = hasher.HashPassword(user, "246810");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        db.AccessPermissions.Add(new AccessPermission
        {
            UserId = user.UserId,
            DoorId = door.DoorId,
            ValidFrom = now.AddDays(-1),
            ValidTo = now.AddDays(30),
            IsActive = true
        });
        await db.SaveChangesAsync();

        var access = CreateAccessService(db);

        // PIN đúng -> Allowed
        var ok = await access.EvaluatePinAndLogAsync(door.DoorId, null, user.UserId, "246810", "pin-ok-1", AccessSource.Simulator);
        Assert.Equal(AccessResults.Allowed, ok.Decision);

        // Sai 5 lần -> tạm khóa
        for (int i = 1; i <= 5; i++)
        {
            var bad = await access.EvaluatePinAndLogAsync(door.DoorId, null, user.UserId, "000000", $"pin-bad-{i}", AccessSource.Simulator);
            Assert.Equal(AccessResults.Denied, bad.Decision);
        }

        // Nhập đúng ngay khi đang bị khóa vẫn phải từ chối
        var whileLocked = await access.EvaluatePinAndLogAsync(door.DoorId, null, user.UserId, "246810", "pin-locked-1", AccessSource.Simulator);
        Assert.Equal(AccessResults.Denied, whileLocked.Decision);
        Assert.Contains("tạm khóa", whileLocked.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task HcSr04_Records77Cm_And_PreservesWhenOnlyDht11Sent()
    {
        using var db = new ApplicationDbContext(_options);
        var door = new Door { Name = SeedData.PrimaryDoorName, Status = EntityStatus.Active, SensorStatus = DoorSensorStatus.Closed };
        db.Doors.Add(door);
        await db.SaveChangesAsync();

        var device = new Device { DeviceName = "ESP32-S3", DeviceCode = "SIM-TEST-01", DoorId = door.DoorId, IsSimulated = true };
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        var deviceSvc = CreateDeviceService(db);

        // Ban đầu null (chưa đo)
        Assert.Null(device.LastDistanceCm);

        // Gửi 77 cm
        await deviceSvc.RecordSensorDataAsync(device.DeviceId, 28.0, 60.0, 77.0, DoorSensorStatus.Closed, AccessSource.Simulator);
        var reloaded = await db.Devices.AsNoTracking().FirstAsync(d => d.DeviceId == device.DeviceId);
        Assert.Equal(77.0, reloaded.LastDistanceCm);

        // Chỉ gửi DHT11 (distanceCm = null) -> không làm mất 77 cm
        await deviceSvc.RecordSensorDataAsync(device.DeviceId, 29.0, 58.0, null, null, AccessSource.Simulator);
        var afterDht = await db.Devices.AsNoTracking().FirstAsync(d => d.DeviceId == device.DeviceId);
        Assert.Equal(77.0, afterDht.LastDistanceCm);

        // Gửi 0 cm -> phân biệt rõ với null
        await deviceSvc.RecordSensorDataAsync(device.DeviceId, 29.0, 58.0, 0.0, null, AccessSource.Simulator);
        var afterZero = await db.Devices.AsNoTracking().FirstAsync(d => d.DeviceId == device.DeviceId);
        Assert.Equal(0.0, afterZero.LastDistanceCm);
    }

    [Fact]
    public async Task DoorOpenTooLong_CreatesSingleAlert_And_ResolvesWhenClosed()
    {
        using var db = new ApplicationDbContext(_options);
        var openedAt = DateTime.UtcNow.AddSeconds(-120);
        var door = new Door
        {
            Name = SeedData.PrimaryDoorName,
            Status = EntityStatus.Active,
            SensorStatus = DoorSensorStatus.Open,
            LastSensorUpdateUtc = openedAt
        };
        db.Doors.Add(door);
        db.SystemSettings.Add(new SystemSetting { DoorOpenThresholdSeconds = 60, PrimaryDoorId = 1 });
        await db.SaveChangesAsync();

        var alerts = CreateAlertService(db);
        var now = DateTime.UtcNow;

        // Gọi 2 lần liên tiếp -> chỉ tạo đúng 1 cảnh báo
        await alerts.CheckDoorOpenTooLongAsync(now);
        await alerts.CheckDoorOpenTooLongAsync(now.AddSeconds(10));
        Assert.Equal(1, await db.Alerts.CountAsync(a => a.Type == AlertTypes.DoorOpenTooLong && !a.IsResolved));

        // Đóng cửa -> tự giải quyết cảnh báo
        door.SensorStatus = DoorSensorStatus.Closed;
        door.LastSensorUpdateUtc = now.AddSeconds(20);
        await db.SaveChangesAsync();
        await alerts.CheckDoorOpenTooLongAsync(now.AddSeconds(25));
        Assert.Equal(0, await db.Alerts.CountAsync(a => a.Type == AlertTypes.DoorOpenTooLong && !a.IsResolved));
    }

    [Fact]
    public async Task DuplicateRequestId_WithSamePayload_ReplaysWithoutCreatingSecondLog()
    {
        using var db = new ApplicationDbContext(_options);
        var door = new Door { Name = SeedData.PrimaryDoorName, Status = EntityStatus.Active, SensorStatus = DoorSensorStatus.Closed };
        db.Doors.Add(door);
        await db.SaveChangesAsync();

        var access = CreateAccessService(db);
        var r1 = await access.EvaluateAndLogAsync(new AccessCheckRequest { DoorId = door.DoorId, CardUid = "FFFFFFFF", RequestId = "dup-1", Source = AccessSource.Simulator });
        var r2 = await access.EvaluateAndLogAsync(new AccessCheckRequest { DoorId = door.DoorId, CardUid = "FFFFFFFF", RequestId = "dup-1", Source = AccessSource.Simulator });

        Assert.False(r1.DuplicateReplayed);
        Assert.True(r2.DuplicateReplayed);
        Assert.Equal(1, await db.AccessLogs.CountAsync());
    }

    [Fact]
    public async Task LegacyDoorLogs_ExcludedFromPrimaryDoorScope()
    {
        using var db = new ApplicationDbContext(_options);
        var legacyDoor = new Door { Name = "Cửa cũ", Status = EntityStatus.Paused };
        var primaryDoor = new Door { Name = SeedData.PrimaryDoorName, Status = EntityStatus.Active };
        db.Doors.AddRange(legacyDoor, primaryDoor);
        await db.SaveChangesAsync();

        db.SystemSettings.Add(new SystemSetting { PrimaryDoorId = primaryDoor.DoorId });
        for (int i = 1; i <= 5; i++)
        {
            db.AccessLogs.Add(new AccessLog
            {
                DoorId = legacyDoor.DoorId,
                CardUidAtScan = "A1B2C301",
                Result = AccessResults.Allowed,
                Reason = "Cũ",
                Source = AccessSource.Simulator,
                RequestId = $"old-{i}",
                AccessTime = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();

        var scope = new DoorScopeService(db);
        var pid = await scope.GetPrimaryDoorIdAsync();
        Assert.Equal(primaryDoor.DoorId, pid);
        Assert.Equal(0, await db.AccessLogs.CountAsync(l => l.DoorId == pid));
        Assert.Equal(5, await db.AccessLogs.CountAsync(l => l.DoorId == legacyDoor.DoorId));
    }

    [Fact]
    public async Task ExpiredPermission_MustDenyCardAccess()
    {
        using var db = new ApplicationDbContext(_options);
        var door = new Door { Name = SeedData.PrimaryDoorName, Status = EntityStatus.Active, SensorStatus = DoorSensorStatus.Closed };
        db.Doors.Add(door);
        await db.SaveChangesAsync();

        var user = new User { FullName = "Người dùng hết hạn", Email = "expired.test@vdk.local", PasswordHash = "x", Status = EntityStatus.Active };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.RfidCards.Add(new RfidCard { UserId = user.UserId, CardUid = "AABBCC02", Status = EntityStatus.Active });
        db.AccessPermissions.Add(new AccessPermission
        {
            UserId = user.UserId,
            DoorId = door.DoorId,
            ValidFrom = DateTime.UtcNow.AddDays(-3),
            ValidTo = DateTime.UtcNow.AddDays(-1),
            IsActive = true
        });
        await db.SaveChangesAsync();

        var result = await CreateAccessService(db).EvaluateAndLogAsync(new AccessCheckRequest
        {
            DoorId = door.DoorId,
            CardUid = "AABBCC02",
            RequestId = "expired-permission-1",
            Source = AccessSource.Simulator
        });

        Assert.Equal(AccessResults.Denied, result.Decision);
        Assert.Contains("hết hạn", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ThreeConsecutiveDeniedScans_CreateOneAlert()
    {
        using var db = new ApplicationDbContext(_options);
        var door = new Door { Name = SeedData.PrimaryDoorName, Status = EntityStatus.Active, SensorStatus = DoorSensorStatus.Closed };
        db.Doors.Add(door);
        db.SystemSettings.Add(new SystemSetting { ConsecutiveDeniedThreshold = 3, PrimaryDoorId = 1 });
        await db.SaveChangesAsync();

        var access = CreateAccessService(db);
        for (var i = 1; i <= 4; i++)
        {
            var result = await access.EvaluateAndLogAsync(new AccessCheckRequest
            {
                DoorId = door.DoorId,
                CardUid = "FFFFFFFF",
                RequestId = $"consecutive-denied-{i}",
                Source = AccessSource.Simulator
            });
            Assert.Equal(AccessResults.Denied, result.Decision);
        }

        var alert = await db.Alerts.SingleAsync(a => a.Type == AlertTypes.ConsecutiveDenied);
        Assert.Equal(AlertSeverities.High, alert.Severity);
        Assert.Contains("3 lần", alert.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(alert.IsResolved);
    }

    private static AlertService CreateAlertService(ApplicationDbContext db)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = new SystemSettingService(db, cache);
        return new AlertService(db, new NoOpHubContext(), settings);
    }

    private static AccessService CreateAccessService(ApplicationDbContext db)
        => new(db, CreateAlertService(db), new NoOpHubContext());

    private static DeviceService CreateDeviceService(ApplicationDbContext db)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var settings = new SystemSettingService(db, cache);
        return new DeviceService(db, CreateAlertService(db), new NoOpHubContext(), settings);
    }

    private sealed class NoOpHubContext : IHubContext<SmartDoorHub>
    {
        public IHubClients Clients { get; } = new NoOpHubClients();
        public IGroupManager Groups { get; } = new NoOpGroupManager();
    }
    private sealed class NoOpHubClients : IHubClients
    {
        private readonly IClientProxy _p = new NoOpProxy();
        public IClientProxy All => _p;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => _p;
        public IClientProxy Client(string connectionId) => _p;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => _p;
        public IClientProxy Group(string groupName) => _p;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => _p;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => _p;
        public IClientProxy User(string userId) => _p;
        public IClientProxy Users(IReadOnlyList<string> userIds) => _p;
    }
    private sealed class NoOpProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class NoOpGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}

