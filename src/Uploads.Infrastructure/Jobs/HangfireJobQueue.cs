using Hangfire;
using Microsoft.Extensions.Logging;
using Uploads.Core.Interfaces;

namespace Uploads.Infrastructure.Jobs;

public class HangfireJobQueue : IJobQueue
{
    private readonly IBackgroundJobClient _client;
    private readonly ILogger<HangfireJobQueue> _logger;

    public HangfireJobQueue(IBackgroundJobClient client, ILogger<HangfireJobQueue> logger)
    {
        _client = client;
        _logger = logger;
    }

    // If the queue is down, the recovery sweep queues it again. So we only log.
    public void EnqueueVerify(Guid documentId)
    {
        TryEnqueue("verify", documentId,
            () => _client.Enqueue<VerifyJob>(j => j.RunAsync(documentId, CancellationToken.None)));
    }

    public void EnqueueScan(Guid documentId)
    {
        _client.Enqueue<ScanJob>(j => j.RunAsync(documentId, CancellationToken.None));
    }

    public void EnqueueNotify(Guid documentId)
    {
        TryEnqueue("notify", documentId ,
            () => _client.Enqueue<NotifyJob>(j => j.RunAsync(documentId, CancellationToken.None)));
    }

    private void TryEnqueue(string name, Guid id, Action enqueue)
    {
        try
        {
            enqueue();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not queue {Job} job for {Id}. The recovery sweep will retry.", name, id);
        }
    }
}
