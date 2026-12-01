using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Notifications;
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

            // Application services
            services.AddScoped<IJobService, JobService>();
            services.AddScoped<IDocumentUploadService, DocumentUploadService>();
            services.AddScoped<IDocumentManagementService, DocumentManagementService>();

            // Storage. Singleton: it keeps one Azure client and caches the SAS signing key.
            services.AddSingleton<IBlobStorage, AzureBlobStorage>();

            // Background Jobs
            services.AddSingleton<IJobQueue, HangfireJobQueue>();
            services.AddScoped<DocumentFinisher>();
            services.AddScoped<VerifyJob>();
            services.AddScoped<ScanJob>();
            services.AddScoped<NotifyJob>();
            services.AddScoped<RecoverySweepJob>();
            services.AddScoped<QuarantineCleanupJob>();
            services.AddScoped<OrphanCleanupJob>();

            services.AddSingleton<INotificationSender, LogNotificationSender>();

            return services;
        }

    }
}
