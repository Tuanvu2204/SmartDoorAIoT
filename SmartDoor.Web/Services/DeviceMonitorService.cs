namespace SmartDoor.Web.Services;

public class DeviceMonitorService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<DeviceMonitorService> _logger;

    public DeviceMonitorService(IServiceProvider services, ILogger<DeviceMonitorService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _services.CreateScope();
                var deviceService = scope.ServiceProvider.GetRequiredService<DeviceService>();
                var alertService = scope.ServiceProvider.GetRequiredService<AlertService>();
                await deviceService.RefreshOfflineDevicesAsync(stoppingToken);
                await alertService.CheckDoorOpenTooLongAsync(DateTime.UtcNow, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lỗi kiểm tra thiết bị Offline.");
            }
        }
    }
}
