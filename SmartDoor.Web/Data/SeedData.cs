using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Data;

public static class SeedData
{
    public const string PrimaryDoorName = "Cửa thông minh";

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
        if (!await db.SystemSettings.AnyAsync())
        {
            db.SystemSettings.Add(new SystemSetting
            {
                SystemName = config["SmartDoor:DefaultSystemName"] ?? "SMART DOOR AIoT",
                OfflineThresholdSeconds = config.GetValue("SmartDoor:DefaultOfflineThresholdSeconds", 15),
                ConsecutiveDeniedThreshold = config.GetValue("SmartDoor:DefaultConsecutiveDeniedThreshold", 3),
                ShowSampleData = config.GetValue("SmartDoor:SeedDemoData", false),
                UpdatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // Chỉ đảm bảo có DUY NHẤT 01 cửa thông minh đang hoạt động
        var primaryDoor = await db.Doors.OrderBy(d => d.DoorId).FirstOrDefaultAsync(d => d.Name == PrimaryDoorName);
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
        else if (primaryDoor.Status != EntityStatus.Active)
        {
            primaryDoor.Status = EntityStatus.Active;
            await db.SaveChangesAsync();
        }

        // Ngừng hoạt động các cửa mẫu cũ (không xóa để bảo toàn khóa ngoại và lịch sử)
        var legacyDoors = await db.Doors
            .Where(d => d.DoorId != primaryDoor.DoorId && d.Status == EntityStatus.Active)
            .ToListAsync();
        if (legacyDoors.Count > 0)
        {
            foreach (var ld in legacyDoors)
            {
                ld.Status = EntityStatus.Paused;
            }
            await db.SaveChangesAsync();
        }

        // Kiểm tra nếu quyền demo đang còn hiệu lực ở cửa cũ (Paused) thì đồng bộ sang Cửa thông minh
        // Không bao giờ khôi phục quyền đã bị thu hồi (IsActive == false) và không tạo trùng
        var legacyActivePerms = await db.AccessPermissions
            .Where(p => p.DoorId != primaryDoor.DoorId && p.IsActive)
            .ToListAsync();
        foreach (var lp in legacyActivePerms)
        {
            var existsOnPrimary = await db.AccessPermissions.AnyAsync(p =>
                p.UserId == lp.UserId && p.DoorId == primaryDoor.DoorId && p.IsActive);
            if (!existsOnPrimary)
            {
                db.AccessPermissions.Add(new AccessPermission
                {
                    UserId = lp.UserId,
                    DoorId = primaryDoor.DoorId,
                    ValidFrom = lp.ValidFrom,
                    ValidTo = lp.ValidTo,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
        }
        if (legacyActivePerms.Count > 0)
        {
            await db.SaveChangesAsync();
        }

        // Chỉ seed dữ liệu minh họa khi bật DemoMode & SeedDemoData
        var isDemo = config.GetValue("SmartDoor:DemoMode", false);
        var seedDemo = config.GetValue("SmartDoor:SeedDemoData", false);
        if (!isDemo || !seedDemo)
        {
            return;
        }

        var hasher = new PasswordHasher<User>();

        // 1. Thiết bị mô phỏng ESP32-S3 gắn vào Cửa thông minh
        var simDevice = await db.Devices.OrderBy(d => d.DeviceId).FirstOrDefaultAsync(d => d.DeviceCode == "SIM-DOOR-01");
        if (simDevice == null)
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
        else if (simDevice.DoorId != primaryDoor.DoorId)
        {
            simDevice.DoorId = primaryDoor.DoorId;
            await db.SaveChangesAsync();
        }

        // 2. Hồ sơ người dùng hư cấu (chỉ tạo nếu chưa tồn tại, không khôi phục quyền đã thu hồi)
        var memberRole = await db.Roles.FirstAsync(r => r.RoleName == RoleNames.Member);
        var viewerRole = await db.Roles.FirstAsync(r => r.RoleName == RoleNames.Viewer);

        var minhAnh = await db.Users.FirstOrDefaultAsync(u => u.Email == "minhanh.demo@smartdoor.local");
        if (minhAnh == null)
        {
            minhAnh = new User
            {
                FullName = "Chí Bảo",
                Email = "minhanh.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            minhAnh.PasswordHash = hasher.HashPassword(minhAnh, "Demo@123456");
            db.Users.Add(minhAnh);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = minhAnh.UserId, RoleId = memberRole.RoleId });
            await db.SaveChangesAsync();

            if (!await db.RfidCards.AnyAsync(c => c.CardUid == "A1B2C301"))
            {
                db.RfidCards.Add(new RfidCard
                {
                    UserId = minhAnh.UserId,
                    CardUid = "A1B2C301",
                    Status = EntityStatus.Active
                });
            }

            var now = DateTime.UtcNow;
            db.AccessPermissions.Add(new AccessPermission
            {
                UserId = minhAnh.UserId,
                DoorId = primaryDoor.DoorId,
                ValidFrom = now.AddDays(-7),
                ValidTo = now.AddYears(1),
                IsActive = true
            });
            await db.SaveChangesAsync();
        }
        else if (minhAnh.FullName == "Minh Anh")
        {
            minhAnh.FullName = "Chí Bảo";
            await db.SaveChangesAsync();
        }

        var hoangNam = await db.Users.FirstOrDefaultAsync(u => u.Email == "hoangnam.demo@smartdoor.local");
        if (hoangNam == null)
        {
            hoangNam = new User
            {
                FullName = "Hoàng Duy",
                Email = "hoangnam.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            hoangNam.PasswordHash = hasher.HashPassword(hoangNam, "Demo@123456");
            db.Users.Add(hoangNam);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = hoangNam.UserId, RoleId = viewerRole.RoleId });
            await db.SaveChangesAsync();

            if (!await db.RfidCards.AnyAsync(c => c.CardUid == "A1B2C308"))
            {
                db.RfidCards.Add(new RfidCard
                {
                    UserId = hoangNam.UserId,
                    CardUid = "A1B2C308",
                    Status = EntityStatus.Locked
                });
            }
            await db.SaveChangesAsync();
        }
        else if (hoangNam.FullName == "Hoàng Nam")
        {
            hoangNam.FullName = "Hoàng Duy";
            await db.SaveChangesAsync();
        }

        var lanHuong = await db.Users.FirstOrDefaultAsync(u => u.Email == "lanhuong.demo@smartdoor.local");
        if (lanHuong == null)
        {
            lanHuong = new User
            {
                FullName = "Phan Tiểu Vy",
                Email = "lanhuong.demo@smartdoor.local",
                Status = EntityStatus.Active,
                CreatedAtUtc = DateTime.UtcNow
            };
            lanHuong.PasswordHash = hasher.HashPassword(lanHuong, "Demo@123456");
            db.Users.Add(lanHuong);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = lanHuong.UserId, RoleId = memberRole.RoleId });
            await db.SaveChangesAsync();
        }
        else if (lanHuong.FullName == "Lan Hương")
        {
            lanHuong.FullName = "Phan Tiểu Vy";
            await db.SaveChangesAsync();
        }

        var trungKien = await db.Users.FirstOrDefaultAsync(u => u.Email == "trungkien.demo@smartdoor.local");
        if (trungKien == null)
        {
            trungKien = new User
            {
                FullName = "Trung Kiên",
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
    }
}
