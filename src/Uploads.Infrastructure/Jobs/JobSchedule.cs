using Hangfire;

namespace Uploads.Infrastructure.Jobs;

public static class JobSchedule
{
    public static void Register(IRecurringJobManager manager, string timeZoneId)
    {
        // Cron.Daily() is "0 0 * * *", which means 12:00am in this time zone.
        var daily = new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId) };

        manager.AddOrUpdate<QuarantineCleanupJob>(
            "cleanup-quarantine", j => j.RunAsync(CancellationToken.None), Cron.Daily(), daily
        );

        manager.AddOrUpdate<OrphanCleanupJob>(
            "cleanup-orphans", j => j.RunAsync(CancellationToken.None), Cron.Daily(), daily
        );

        manager.AddOrUpdate<RecoverySweepJob>("recovery-sweep", j => j.RunAsync(CancellationToken.None), "*/5 * * * *");
    }
}
