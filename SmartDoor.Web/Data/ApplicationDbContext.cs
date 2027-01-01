using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Models;

namespace SmartDoor.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Door> Doors => Set<Door>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<RfidCard> RfidCards => Set<RfidCard>();
    public DbSet<AccessPermission> AccessPermissions => Set<AccessPermission>();
    public DbSet<AccessLog> AccessLogs => Set<AccessLog>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<SensorReading> SensorReadings => Set<SensorReading>();
    public DbSet<BatteryTest> BatteryTests => Set<BatteryTest>();
    public DbSet<BatteryReading> BatteryReadings => Set<BatteryReading>();
    public DbSet<FaceProfile> FaceProfiles => Set<FaceProfile>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(r => r.RoleName).IsUnique();
        });

        modelBuilder.Entity<UserRole>(e =>
        {
            e.HasKey(ur => new { ur.UserId, ur.RoleId });
            e.HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Door>(e =>
        {
            e.HasIndex(d => d.Name);
        });

        modelBuilder.Entity<Device>(e =>
        {
            e.HasIndex(d => d.DeviceCode).IsUnique();
            e.HasOne(d => d.Door).WithMany(dr => dr.Devices).HasForeignKey(d => d.DoorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RfidCard>(e =>
        {
            e.HasIndex(c => c.CardUid).IsUnique();
            e.HasOne(c => c.User).WithMany(u => u.RfidCards).HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AccessPermission>(e =>
        {
            e.HasIndex(p => new { p.UserId, p.DoorId, p.IsActive });
            e.HasOne(p => p.User).WithMany(u => u.AccessPermissions).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Door).WithMany(d => d.AccessPermissions).HasForeignKey(p => p.DoorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AccessLog>(e =>
        {
            e.HasIndex(l => new { l.DoorId, l.AccessTime });
            e.HasIndex(l => new { l.UserId, l.AccessTime });
            e.HasIndex(l => new { l.Source, l.DeviceId, l.RequestId }).IsUnique();
            e.HasOne(l => l.User).WithMany(u => u.AccessLogs).HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(l => l.Door).WithMany(d => d.AccessLogs).HasForeignKey(l => l.DoorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(l => l.Device).WithMany().HasForeignKey(l => l.DeviceId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Alert>(e =>
        {
            e.HasIndex(a => new { a.IsResolved, a.CreatedAt });
            e.HasIndex(a => a.IncidentKey);
            e.HasOne(a => a.Door).WithMany(d => d.Alerts).HasForeignKey(a => a.DoorId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(a => a.ResolvedByUser).WithMany().HasForeignKey(a => a.ResolvedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SensorReading>(e =>
        {
            e.HasIndex(s => new { s.DeviceId, s.RecordedAt });
            e.HasOne(s => s.Device).WithMany(d => d.SensorReadings).HasForeignKey(s => s.DeviceId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BatteryTest>(e =>
        {
            e.HasIndex(b => new { b.DeviceId, b.RecordedAtUtc });
            e.HasIndex(b => b.Status);
            e.HasOne(b => b.Device).WithMany(d => d.BatteryTests).HasForeignKey(b => b.DeviceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.Door).WithMany().HasForeignKey(b => b.DoorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.CreatedByUser).WithMany().HasForeignKey(b => b.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BatteryReading>(e =>
        {
            e.HasIndex(b => new { b.BatteryTestId, b.RecordedAtUtc });
            e.HasIndex(b => new { b.DeviceId, b.RecordedAtUtc });
            e.HasOne(b => b.BatteryTest).WithMany().HasForeignKey(b => b.BatteryTestId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(b => b.Device).WithMany(d => d.BatteryReadings).HasForeignKey(b => b.DeviceId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FaceProfile>(e =>
        {
            e.HasOne(f => f.User).WithMany(u => u.FaceProfiles).HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

