using Microsoft.Extensions.Logging;
using Uploads.Core.Interfaces;

namespace Uploads.Infrastructure.Notifications;

// Temporary. later replaces it with SignalR.
public class LogNotificationSender : INotificationSender
{
    private readonly ILogger<LogNotificationSender> _logger;

    public LogNotificationSender(ILogger<LogNotificationSender> logger)
    {
        _logger = logger;
    }

    public Task SendBatchSummaryAsync(BatchSummary s, CancellationToken ct)
    {
        _logger.LogInformation(
            "Job {JobNo}: {Succeeded} of {Total} files uploaded. Infected: {Infected}. Failed: {Failed}. (user {UserId})",
            s.JobNo, s.SucceededFiles, s.TotalFiles,
            string.Join(", ", s.InfectedFiles.Select(f => f.FileName)),
            string.Join(", ", s.FailedFiles.Select(f => f.FileName)),
            s.UserId);

        return Task.CompletedTask;
    }
}