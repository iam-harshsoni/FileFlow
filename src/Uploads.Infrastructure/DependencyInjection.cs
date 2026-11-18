using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
        {
            ArgumentException.ThrowIfNullOrEmpty(connectionString);

            return services.AddDbContext<UploadsDbContext>(o => o.UseNpgsql(connectionString));
        }

    }
}
