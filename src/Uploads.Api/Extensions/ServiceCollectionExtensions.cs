using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.SignalR;
using Uploads.Api.Services;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;

namespace Uploads.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAngularCors(this IServiceCollection services, IConfiguration config)
    {
        var origins = config.GetSection("AllowedOrigins").Get<string?[]>() ?? [];

        return services.AddCors(o => o.AddDefaultPolicy(p => p
                .WithOrigins(origins!)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()));
    }

    public static IServiceCollection AddUploadOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<UploadOptions>()
            .Bind(config.GetSection(UploadOptions.SectionName))
            .Validate(x => x.MaxFileSizeBytes > 0 && x.AllowedExtensions is { Length: > 0 })
            .ValidateOnStart();

        services.AddOptions<BlobStorageOptions>()
            .Bind(config.GetSection(BlobStorageOptions.SectionName))
            .Validate(x => !string.IsNullOrWhiteSpace(x.ConnectionString) || !string.IsNullOrWhiteSpace(x.AccountUrl), "Set BlobStorage:ConnectionString or BlobStorage:AccountUrl.")
            .Validate(o => o.BlockSizeBytes is >= 1_048_576 and <= 104_857_600, "BlobSizeBytes must be between 1 MB and 100 MB.")
            .Validate(o => o.SasMinutes is >= 0 and <= 60, "SasMinutes must be between 1 and 60.");

        services.AddOptions<CleanupOptions>().Bind(config.GetSection(CleanupOptions.SectionName));
        services.AddOptions<WorkerOptions>().Bind(config.GetSection(WorkerOptions.SectionName));

        return services;
    }

    public static IServiceCollection AddRealtimeNotifications(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<IUserIdProvider, AppUserIdProvider>();
        services.AddSingleton<INotificationSender, SignalRNotificationSender>();

        return services;
    }

    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration config, string connectionString)
    {
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(o => o.UseNpgsqlConnection(connectionString))
            .UseFilter(new AutomaticRetryAttribute { Attempts = 5 }));

        // One worker group per queue, so each kind of work can be scaled on its own.
        var workers = config.GetSection(WorkerOptions.SectionName).Get<WorkerOptions>() ?? new WorkerOptions();

        services.AddWorker("verify-worker", "verify", workers.VerifyWorkers);
        services.AddWorker("scan-worker", "scan", workers.ScanWorkers);
        services.AddWorker("notify-worker", "notify", workers.NotifyWorker);
        services.AddWorker("maintenance-worker", "maintenance", workerCount: 1);

        return services;
    }

    private static void AddWorker(this IServiceCollection services, string serverName, string queue, int workerCount)
    {
        services.AddHangfireServer(o =>
        {
            o.ServerName = serverName;
            o.Queues = [queue];
            o.WorkerCount = workerCount;
        });

    }
}
