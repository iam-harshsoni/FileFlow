using System.Security.Claims;
using Uploads.Core.Interfaces;

namespace Uploads.Api.Services
{
    public class CurrentUser: ICurrentUser
    {
        private readonly IHttpContextAccessor _accessor;
        private readonly IHostEnvironment _env;

        public CurrentUser(IHttpContextAccessor accessor, IHostEnvironment env)
        {
            _accessor = accessor;
            _env      = env;
        }

        public string UserId
        {
            get
            {
                var id = _accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(id))
                {
                    return id;
                }

                  // Auth is not part of this feature yet. Dev fallback only.
                if (_env.IsDevelopment())
                {
                    return "dev-user";
                }

                throw new InvalidOperationException("No Authenticated user.");
            }
        }
    }
}
