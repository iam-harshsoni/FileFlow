using Hangfire;
using Microsoft.EntityFrameworkCore;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

public class NotifyJob
{
    private readonly UploadsDbContext _db;
    private readonly INotificationSender _sender;
    private readonly TimeProvider _time;

    public NotifyJob(UploadsDbContext db, INotificationSender sender, TimeProvider time)
    {
        _db = db;
        _sender = sender;
        _time = time;
    }

    [Queue("notify")]
    public async Task RunAsync(Guid batchId, CancellationToken ct)
    {
        var final = DocumentStatuses.Final;
        var now = (DateTime?)_time.GetUtcNow().UtcDateTime;

        // Claim: only the first call that sees "all files finished" changes rows.
        // Every other call gets 0 and stops. So the summary goes out once.
        var claimed = await _db.JobDocuments
            .Where(d => d.BatchId == batchId
                     && d.NotifiedAtUtc == null
                     && !_db.JobDocuments.Any(o => o.BatchId == batchId && !final.Contains(o.Status)))
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.NotifiedAtUtc, now), ct);

        if (claimed == 0) return;

        var docs = await _db.JobDocuments.AsNoTracking()
            .Where(d => d.BatchId == batchId)
            .Select(d => new
            {
                d.FileName,
                d.Status,
                d.FailureReason,
                d.JobId,
                d.Job.JobNo,
                d.Job.CreatedByUserId
            })
            .ToListAsync(ct);

        if (docs.Count == 0) return;

        var first = docs[0];

        var summary = new BatchSummary(
            batchId, first.JobId, first.JobNo, first.CreatedByUserId,
            docs.Count,
            docs.Count(d => d.Status == DocumentStatus.Clean),
            docs.Where(d => d.Status == DocumentStatus.Infected)
                .Select(d => new FileProblem(d.FileName, d.FailureReason ?? "")).ToList(),
            docs.Where(d => d.Status is DocumentStatus.Failed or DocumentStatus.Expired)
                .Select(d => new FileProblem(d.FileName, d.FailureReason ?? "")).ToList());

        await _sender.SendBatchSummaryAsync(summary, ct);
    }
}