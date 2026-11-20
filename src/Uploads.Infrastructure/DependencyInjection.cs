using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Persistence;
using Uploads.Infrastructure.Services;
using Uploads.Infrastructure.Storage;

namespace Uploads.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
        {
            ArgumentException.ThrowIfNullOrEmpty(connectionString);
            services.AddDbContext<UploadsDbContext>(o => o.UseNpgsql(connectionString));

            services.AddSingleton(TimeProvider.System);

            services.AddScoped<IJobService, JobService>();
            services.AddScoped<IBlobStorage, AzureBlobStorage>();
            services.AddScoped<IJobQueue, NoOpJobQueue>();
            services.AddScoped<IDocumentUploadService, DocumentUploadService>();

            return services;
        }

    }
}
