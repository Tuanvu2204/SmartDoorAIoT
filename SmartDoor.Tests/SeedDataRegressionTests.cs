using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Tests;

public class SeedDataRegressionTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public SeedDataRegressionTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;
        using var db = new ApplicationDbContext(_options);
        db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private static IConfiguration BuildConfig(bool demoMode, bool seedDemoData)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SmartDoor:DemoMode"] = demoMode.ToString(),
                ["SmartDoor:SeedDemoData"] = seedDemoData.ToString(),
                ["SmartDoor:DefaultSystemName"] = "VDK",
                ["SmartDoor:DefaultOfflineThresholdSeconds"] = "15",
                ["SmartDoor:DefaultConsecutiveDeniedThreshold"] = "3"
            })
            .Build();
    }

    [Fact]
    public async Task RevokedPermissionOnPrimaryDoor_MustStayDenied_AfterTwoRestarts_EvenWhenLegacyDoorHasActivePermission()
    {
        var configOff = BuildConfig(demoMode: false, seedDemoData: false);

        // Arrange: Legacy door (Paused) + Primary door (Active) + User with active card and permission on both doors
        int userId, primaryDoorId;
        using (var db = new ApplicationDbContext(_options))
        {
            var legacyDoor = new Door { Name = "Cửa cũ", Location = "Cũ", Status = EntityStatus.Paused, SensorStatus = DoorSensorStatus.Closed };
            var primaryDoor = new Door { Name = SeedData.PrimaryDoorName, Location = "Chính", Status = EntityStatus.Active, SensorStatus = DoorSensorStatus.Closed };
            db.Doors.AddRange(legacyDoor, primaryDoor);
            await db.SaveChangesAsync();
            primaryDoorId = primaryDoor.DoorId;

            var user = new User { FullName = "Nguyễn Chí Bảo", Email = "bao.test@vdk.local", PasswordHash = "hash", Status = EntityStatus.Active };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userId = user.UserId;

            db.RfidCards.Add(new RfidCard { UserId = user.UserId, CardUid = "AABBCC01", Status = EntityStatus.Active });

            var now = DateTime.UtcNow;
            db.AccessPermissions.AddRange(
                new AccessPermission { UserId = user.UserId, DoorId = legacyDoor.DoorId, ValidFrom = now.AddDays(-1), ValidTo = now.AddDays(30), IsActive = true },
                new AccessPermission { UserId = user.UserId, DoorId = primaryDoor.DoorId, ValidFrom = now.AddDays(-1), ValidTo = now.AddDays(30), IsActive = true }
            );
            await db.SaveChangesAsync();
        }

        // Act 1: Scan valid card -> Allowed
        using (var db = new ApplicationDbContext(_options))
        {
            var svc = CreateAccessService(db);
            var res1 = await svc.EvaluateAndLogAsync(new AccessCheckRequest
            {
                DoorId = primaryDoorId,
                CardUid = "AABBCC01",
                RequestId = "req-1",
                Source = AccessSource.Simulator
            });
            Assert.Equal(AccessResults.Allowed, res1.Decision);

            // Revoke permission on Primary Door
            var perm = await db.AccessPermissions.FirstAsync(p => p.UserId == userId && p.DoorId == primaryDoorId);
            perm.IsActive = false;
            await db.SaveChangesAsync();

            // Scan again -> Denied
            var res2 = await svc.EvaluateAndLogAsync(new AccessCheckRequest
            {
                DoorId = primaryDoorId,
                CardUid = "AABBCC01",
                RequestId = "req-2",
                Source = AccessSource.Simulator
            });
            Assert.Equal(AccessResults.Denied, res2.Decision);
        }

        // Act 2: Restart app twice with DemoMode=false, SeedDemoData=false
        using (var db = new ApplicationDbContext(_options))
        {
            await SeedData.InitializeAsync(db, configOff);
            await SeedData.InitializeAsync(db, configOff);

            var svc = CreateAccessService(db);
            var res3 = await svc.EvaluateAndLogAsync(new AccessCheckRequest
            {
                DoorId = primaryDoorId,
                CardUid = "AABBCC01",
                RequestId = "req-3",
                Source = AccessSource.Simulator
            });
            Assert.Equal(AccessResults.Denied, res3.Decision);
        }
    }

    [Fact]
    public async Task PausedPrimaryDoor_MustStayPaused_AfterRestart()
    {
        var configOff = BuildConfig(demoMode: false, seedDemoData: false);

        int primaryDoorId;
        using (var db = new ApplicationDbContext(_options))
        {
            var primaryDoor = new Door { Name = SeedData.PrimaryDoorName, Location = "Chính", Status = EntityStatus.Paused, SensorStatus = DoorSensorStatus.Closed };
            db.Doors.Add(primaryDoor);
            await db.SaveChangesAsync();
            primaryDoorId = primaryDoor.DoorId;
        }

        using (var db = new ApplicationDbContext(_options))
        {
            await SeedData.InitializeAsync(db, configOff);
            var door = await db.Doors.FirstAsync(d => d.DoorId == primaryDoorId);
            Assert.Equal(EntityStatus.Paused, door.Status);
        }
    }

    private static AccessService CreateAccessService(ApplicationDbContext db)
    {
        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        var settings = new SystemSettingService(db, cache);
        var hub = new NoOpHubContext();
        var alerts = new AlertService(db, hub, settings);
        return new AccessService(db, alerts, hub);
    }

    private sealed class NoOpHubContext : IHubContext<SmartDoorHub>
    {
        public IHubClients Clients { get; } = new NoOpHubClients();
        public IGroupManager Groups { get; } = new NoOpGroupManager();
    }

    private sealed class NoOpHubClients : IHubClients
    {
        private readonly IClientProxy _proxy = new NoOpClientProxy();
        public IClientProxy All => _proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => _proxy;
        public IClientProxy Client(string connectionId) => _proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => _proxy;
        public IClientProxy Group(string groupName) => _proxy;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => _proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => _proxy;
        public IClientProxy User(string userId) => _proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => _proxy;
    }

    private sealed class NoOpClientProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class NoOpGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}

