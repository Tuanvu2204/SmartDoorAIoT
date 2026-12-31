using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Data;

public static class SeedData
{
    public const string PrimaryDoorName = "Cửa thông minh";
    public const string CurrentSeedVersion = "vdk-demo-2.0";

    public static async Task InitializeAsync(ApplicationDbContext db, IConfiguration config)
    {
        // Luôn đảm bảo các vai trò cơ bản tồn tại
        var roleNames = new[] { RoleNames.Admin, RoleNames.Viewer, RoleNames.Member };
        foreach (var rn in roleNames)
        {
            if (!await db.Roles.AnyAsync(r => r.RoleName == rn))
            {
                db.Roles.Add(new Role { RoleName = rn });
            }
        }
        await db.SaveChangesAsync();

        // Luôn đảm bảo có 1 bản ghi SystemSetting
        var setting = await db.SystemSettings.OrderBy(s => s.SettingId).FirstOrDefaultAsync();
        if (setting == null)
        {
            setting = new SystemSetting
            {
                SystemName = config["SmartDoor:DefaultSystemName"] ?? "VDK",
                OfflineThresholdSeconds = config.GetValue("SmartDoor:DefaultOfflineThresholdSeconds", 15),
                ConsecutiveDeniedThreshold = config.GetValue("SmartDoor:DefaultConsecutiveDeniedThreshold", 3),
                DoorOpenThresholdSeconds = config.GetValue("SmartDoor:DefaultDoorOpenThresholdSeconds", 60),
                ShowSampleData = config.GetValue("SmartDoor:SeedDemoData", false),
                UpdatedAtUtc = DateTime.UtcNow
            };
            db.SystemSettings.Add(setting);
            await db.SaveChangesAsync();
        }

        // Xác định cửa chính qua PrimaryDoorId bền vững. KHÔNG tự kích hoạt lại cửa đang Paused.
        Door? primaryDoor = null;
        if (setting.PrimaryDoorId is int pid && pid > 0)
        {
            primaryDoor = await db.Doors.FirstOrDefaultAsync(d => d.DoorId == pid);
        }

        if (primaryDoor == null)
        {
            primaryDoor = await db.Doors.OrderBy(d => d.DoorId).FirstOrDefaultAsync(d => d.Name == PrimaryDoorName);
            if (primaryDoor == null)
            {
                primaryDoor = new Door
                {
                    Name = PrimaryDoorName,
                    Location = "Cửa ra vào thông minh (ESP32-S3)",
                    Status = EntityStatus.Active,
                    SensorStatus = DoorSensorStatus.Unknown
                };
                db.Doors.Add(primaryDoor);
                await db.SaveChangesAsync();
            }

            setting.PrimaryDoorId = primaryDoor.DoorId;
            setting.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        // Chỉ seed dữ liệu minh họa MỘT LẦN trên DB demo mới khi được cấu hình cho phép
        var isDemo = config.GetValue("SmartDoor:DemoMode", false);
        var seedDemo = config.GetValue("SmartDoor:SeedDemoData", false);
        if (!isDemo || !seedDemo)
        {
            return;
        }

        // Nếu đã từng khởi tạo dữ liệu mẫu trước đó thì TUYỆT ĐỐI không ghi đè hay tạo lại
        if (!string.IsNullOrEmpty(setting.SeedVersion) || setting.SeedCompletedAtUtc.HasValue)
        {
            return;
        }

        var hasher = new PasswordHasher<User>();

        // 1. Thiết bị mô phỏng ESP32-S3 gắn vào Cửa thông minh (chỉ tạo nếu chưa có)
        if (!await db.Devices.AnyAsync(d => d.DeviceCode == "SIM-DOOR-01"))
        {
            db.Devices.Add(new Device
            {
                DeviceName = "ESP32-S3 Mô phỏng",
                DeviceCode = "SIM-DOOR-01",
                DoorId = primaryDoor.DoorId,
                Status = DeviceConnectionStatus.Waiting,
                IsSimulated = true,
                SignalCount = 0
            });
            await db.SaveChangesAsync();
        }

        // 2. Hồ sơ người dùng demo (chỉ tạo khi bảng Users hoàn toàn trống hoặc chưa có Admin/member demo)
        if (!await db.Users.AnyAsync())
        {
            var memberRole = await db.Roles.FirstAsync(r => r.RoleName == RoleNames.Member);
            var viewerRole = await db.Roles.FirstAsync(r => r.RoleName == RoleNames.Viewer);

            var chiBao = new User
            {
                FullName = "Nguyễn Chí Bảo",
                Email = "chibao.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            chiBao.PasswordHash = hasher.HashPassword(chiBao, "Demo@123456");
            chiBao.PinHash = hasher.HashPassword(chiBao, "123456");
            db.Users.Add(chiBao);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = chiBao.UserId, RoleId = memberRole.RoleId });
            db.RfidCards.Add(new RfidCard { UserId = chiBao.UserId, CardUid = "A1B2C301", Status = EntityStatus.Active });
            var now = DateTime.UtcNow;
            db.AccessPermissions.Add(new AccessPermission
            {
                UserId = chiBao.UserId,
                DoorId = primaryDoor.DoorId,
                ValidFrom = now.AddDays(-7),
                ValidTo = now.AddYears(1),
                IsActive = true
            });

            var hoangDuy = new User
            {
                FullName = "Phan Nguyễn Hoàng Duy",
                Email = "hoangduy.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            hoangDuy.PasswordHash = hasher.HashPassword(hoangDuy, "Demo@123456");
            db.Users.Add(hoangDuy);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = hoangDuy.UserId, RoleId = viewerRole.RoleId });
            db.RfidCards.Add(new RfidCard { UserId = hoangDuy.UserId, CardUid = "A1B2C308", Status = EntityStatus.Locked });

            var tieuVy = new User
            {
                FullName = "Phan Tiểu Vy",
                Email = "tieuvy.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            tieuVy.PasswordHash = hasher.HashPassword(tieuVy, "Demo@123456");
            db.Users.Add(tieuVy);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = tieuVy.UserId, RoleId = memberRole.RoleId });

            var trungKien = new User
            {
                FullName = "Huỳnh Lê Trung Kiên",
                Email = "trungkien.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            trungKien.PasswordHash = hasher.HashPassword(trungKien, "Demo@123456");
            db.Users.Add(trungKien);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = trungKien.UserId, RoleId = memberRole.RoleId });

            await db.SaveChangesAsync();
        }

        // Đánh dấu đã hoàn tất seed dữ liệu mẫu
        setting.SeedVersion = CurrentSeedVersion;
        setting.SeedCompletedAtUtc = DateTime.UtcNow;
        setting.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }
}
