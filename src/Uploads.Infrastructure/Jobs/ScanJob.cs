using Azure;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

public class ScanJob
{
    private readonly UploadsDbContext _db;
    private readonly IBlobStorage _blobs;
    private readonly IMalwareScanner _scanner;
    private readonly DocumentFinisher _finisher;
    private readonly ILogger<ScanJob> _logger;

    public ScanJob(
        UploadsDbContext db, IBlobStorage blobs, IMalwareScanner scanner,
        DocumentFinisher finisher, ILogger<ScanJob> logger)
    {
        _db = db;
        _blobs = blobs;
        _scanner = scanner;
        _finisher = finisher;
        _logger = logger;
    }

    [Queue("scan")]
    public async Task RunAsync(Guid documentId, CancellationToken ct)
    {
        var doc = await _db.JobDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId, ct);

        // Accepts Scanning too, so a retry after a crash continues the work.
        if (doc is null || !DocumentStatuses.Processing.Contains(doc.Status)) return;

        await _db.JobDocuments
            .Where(d => d.Id == doc.Id && d.Status == DocumentStatus.Uploaded)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DocumentStatus.Scanning), ct);

        try
        {
            var result = await _scanner.ScanAsync(doc.BlobName, doc.BlobETag!, ct);

            if (result.IsInfected)
            {
                // Stays in quarantine. Cleanup job 1 removes it after 24 hours.
                await _finisher.FinishAsync(
                    doc.Id, DocumentStatuses.Processing, DocumentStatus.Infected,
                    $"Malware detected: {result.Threat}", ct);
                return;
            }

            // Order matters: copy and verify, then database, then delete the quarantine copy.
            await _blobs.CopyToCleanAsync(doc.BlobName, doc.BlobETag!, doc.SizeBytes, ct);

            var finished = await _finisher.FinishAsync(
                doc.Id, DocumentStatuses.Processing, DocumentStatus.Clean, null, ct);

            if (finished) await DeleteQuarantineCopyAsync(doc.BlobName, ct);
        }
        catch (RequestFailedException ex) when (ex.Status is 404 or 412)
        {
            // 404: blob is gone. 412: blob changed after upload. Retrying will not help.
            var problem = ex.Status == 404
                ? "File was not found in storage."
                : "File changed after upload.";

            await _finisher.FinishAsync(
                doc.Id, DocumentStatuses.Processing, DocumentStatus.Failed,
                $"{problem} Please upload it again.", ct);
        }
    }

    private async Task DeleteQuarantineCopyAsync(string blobName, CancellationToken ct)
    {
        try
        {
            await _blobs.DeleteAsync(BlobArea.Quarantine, blobName, ct);
        }
        catch (Exception ex)
        {
            // Harmless. Cleanup job 1 removes it later.
            _logger.LogWarning(ex, "Could not delete the quarantine copy of {BlobName}.", blobName);
        }
    }
}