using Microsoft.EntityFrameworkCore;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

// The only place that moves a document into a final status.
// Conditional update: if someone else already finished it, nothing changes and we return false.
public class DocumentFinisher
{
    private readonly UploadsDbContext _db;
    private readonly IJobQueue _queue;
    private readonly TimeProvider _time;

    public DocumentFinisher(UploadsDbContext db, IJobQueue queue, TimeProvider time)
    {
        _db = db;
        _queue = queue;
        _time = time;
    }

    public async Task<bool> FinishAsync(Guid documentId, DocumentStatus[] from, DocumentStatus to, string? reason, CancellationToken ct)
    {
        var now = (DateTime?)_time.GetUtcNow().UtcDateTime;

        var changed = await _db.JobDocuments
            .Where(d => d.Id == documentId && from.Contains(d.Status))
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.Status, to)
                .SetProperty(d => d.FailureReason, reason)
                .SetProperty(d => d.CompletedAtUtc, now), ct);

        if (changed == 0) return false;

        var batchId = await _db.JobDocuments
            .Where(x => x.Id == documentId)
            .Select(x => x.BatchId)
            .FirstAsync(ct);

        _queue.EnqueueNotify(batchId);
        return true;
    }
}
