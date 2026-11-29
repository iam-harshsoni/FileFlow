using Uploads.Core.Interfaces;

namespace Uploads.Tests.Support;

public sealed class FakeCurrentUser(string userId = "user-1") : ICurrentUser
{
    public string UserId { get; set; } = userId;
}
