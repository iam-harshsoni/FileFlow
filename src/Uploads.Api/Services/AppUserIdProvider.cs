using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace Uploads.Api.Services;

public class AppUserIdProvider : IUserIdProvider
{
    private readonly IHostEnvironment _env;

    public AppUserIdProvider(IHostEnvironment env)
    {
        _env = env;
    }

    public string? GetUserId(HubConnectionContext connection)
    {
        return connection.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? (_env.IsDevelopment() ? "dev-user" : null);
    }
}
