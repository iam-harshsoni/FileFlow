using Microsoft.AspNetCore.SignalR;
using Uploads.Api.Hubs;
using Uploads.Core.Interfaces;

namespace Uploads.Api.Services;

public class SignalRNotificationSender: INotificationSender
{
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<SignalRNotificationSender> _logger;

    public SignalRNotificationSender(IHubContext<NotificationHub> hub, ILogger<SignalRNotificationSender> logger)
    {
        _hub    = hub;
        _logger = logger;
    }

    public async Task SendBatchSummaryAsync(BatchSummary s, CancellationToken ct)
    {
        _logger.LogInformation(
            "Job {jobNo} : {Succeeded} of {Total} files uploaded, {Infected} blocked, {Failed} failed",
            s.JobNo, s.SucceededFiles, s.TotalFiles, s.InfectedFiles, s.FailedFiles);

        await _hub.Clients.User(s.UserId).SendAsync(
            "batchCompleted",
            new { s.BatchId, s.JobId, s.JobNo, s.TotalFiles, s.SucceededFiles, s.InfectedFiles, s.FailedFiles },
            ct);
    }
}
