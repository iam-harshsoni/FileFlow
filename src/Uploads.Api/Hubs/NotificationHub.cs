using Microsoft.AspNetCore.SignalR;

namespace Uploads.Api.Hubs;

public class NotificationHub : Hub
{
    public override Task OnConnectedAsync()
    {
        if (Context.UserIdentifier is null)
        {
            Context.Abort();
        }

        return base.OnConnectedAsync();
    }
}
