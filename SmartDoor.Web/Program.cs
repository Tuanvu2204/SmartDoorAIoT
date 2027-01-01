using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SmartDoor.Web.Data;
using SmartDoor.Web.Hubs;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Xác định database provider rõ ràng (không tự động fallback khi lỗi)
var provider = (builder.Configuration["DatabaseProvider"] ?? "SqlServer").Trim();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        var conn = builder.Configuration.GetConnectionString("SmartDoorSqlite") ?? "Data Source=App_Data/smartdoor-demo.db";
        var dbDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dbDir);
        if (conn.Contains("App_Data/", StringComparison.OrdinalIgnoreCase) && !conn.Contains(Path.DirectorySeparatorChar + ":"))
        {
            var rel = conn.Replace("Data Source=", "", StringComparison.OrdinalIgnoreCase).Trim();
            var full = Path.Combine(builder.Environment.ContentRootPath, rel);
            conn = $"Data Source={full}";
        }
        options.UseSqlite(conn);
    }
    else
    {
        var conn = builder.Configuration.GetConnectionString("SmartDoor")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:SmartDoor trong cấu hình.");
        options.UseSqlServer(conn);
    }
});

// Authentication & Authorization
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole(RoleNames.Admin));
    options.AddPolicy("ViewerOrAdmin", p => p.RequireRole(RoleNames.Admin, RoleNames.Viewer));
});

// Services
builder.Services.AddMemoryCache();
builder.Services.AddScoped<SystemSettingService>();
builder.Services.AddScoped<DoorScopeService>();
builder.Services.AddScoped<AlertService>();
builder.Services.AddScoped<AccessService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<BatteryService>();
builder.Services.AddHostedService<DeviceMonitorService>();
builder.Services.AddHttpClient();

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

// Khởi tạo schema và seed dữ liệu mẫu (chỉ khi DemoMode & SeedDemoData = true)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        await db.Database.EnsureCreatedAsync();
        await SqliteSchemaUpgrader.EnsureColumnsAsync(db);
    }
    else
    {
        await db.Database.MigrateAsync();
    }
    await SeedData.InitializeAsync(db, app.Configuration);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<SmartDoorHub>("/hubs/smartdoor");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
