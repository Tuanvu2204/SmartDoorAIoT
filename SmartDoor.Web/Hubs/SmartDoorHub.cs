using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SmartDoor.Web.Hubs;

[Authorize]
public class SmartDoorHub : Hub
{
    public const string DashboardGroup = "dashboard-viewers";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, DashboardGroup);
        await base.OnConnectedAsync();
    }
}

