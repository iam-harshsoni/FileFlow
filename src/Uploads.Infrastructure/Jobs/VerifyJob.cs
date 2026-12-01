using Hangfire;
using Microsoft.EntityFrameworkCore;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

// Quick checks first, so a broken file is rejected before the slow scan.
public class VerifyJob
{
    private readonly UploadsDbContext _db;
    private readonly IBlobStorage _blobs;
    private readonly IJobQueue _queue;
    private readonly DocumentFinisher _finisher;

    public VerifyJob(UploadsDbContext db, IBlobStorage blobs, IJobQueue queue, DocumentFinisher finisher)
    {
        _db = db;
        _blobs = blobs;
        _queue = queue;
        _finisher = finisher;
    }

    [Queue("verify")]
    public async Task RunAsync(Guid documentId, CancellationToken ct)
    {
        var doc = await _db.JobDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == documentId, ct);

        if (doc is null || doc.Status != DocumentStatus.Uploaded)
        {
            return;
        }

        var blob = await _blobs.GetBlobInfoAsync(BlobArea.Quarantine, doc.BlobName, ct);
        var problem = FindProblem(doc, blob);

        if (problem is not null)
        {
            await _finisher.FinishAsync(
                doc.Id, DocumentStatuses.Processing, DocumentStatus.Failed,
                $"{problem} Please upload it again", ct);
            return;
        }

        _queue.EnqueueScan(doc.Id);
    }

    private static string? FindProblem(JobDocument doc, CommittedBlob? blob)
    {
        if (blob is null) return "File was not found in storage.";
        if (blob.SizeBytes != doc.SizeBytes) return "File size does not match.";
        if (blob.ETag != doc.BlobETag) return "File changed after upload.";

        return null;
    }
}
