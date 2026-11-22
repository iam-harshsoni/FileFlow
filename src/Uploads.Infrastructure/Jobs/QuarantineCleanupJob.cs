using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

// Cleanup 1. Daily at 12:00am IST.
public class QuarantineCleanupJob
{
    private readonly UploadsDbContext _db;
    private readonly IBlobStorage _blobs;
    private readonly DocumentFinisher _finisher;
    private readonly TimeProvider _time;
    private readonly CleanupOptions _options;
    private readonly ILogger<QuarantineCleanupJob> _logger;

    public QuarantineCleanupJob(
        UploadsDbContext db, IBlobStorage blobs, DocumentFinisher finisher,
        TimeProvider time, IOptions<CleanupOptions> options, ILogger<QuarantineCleanupJob> logger)
    {
        _db = db;
        _blobs = blobs;
        _finisher = finisher;
        _time = time;
        _options = options.Value;
        _logger = logger;
    }

    [Queue("maintenance")]
    public async Task RunAsync(CancellationToken ct)
    {
        var cutoff = _time.GetUtcNow().UtcDateTime.AddHours(-_options.QuarantineRetentionHours);
        var notUploaded = DocumentStatuses.NotUploaded;

        // 1. Upload never finished in time. Mark as Expired and tell the user.
        var stale = await _db.JobDocuments
            .Where(d => notUploaded.Contains(d.Status) && d.CreatedAtUtc < cutoff)
            .Select(d => d.Id).ToListAsync(ct);

        foreach (var id in stale)
        {
            await _finisher.FinishAsync(
                id, notUploaded, DocumentStatus.Expired,
                "Upload was not completed in time. Please upload the file again.", ct);
        }

        // 2. Delete old files from quarantine.
        await foreach (var page in _blobs.ListPagesAsync(BlobArea.Quarantine, ct))
        {
            var old = page.Where(b => b.LastModifiedUtc < cutoff).Select(b => b.Name).ToList();
            if (old.Count == 0) continue;

            var statuses = await _db.JobDocuments
                .Where(d => old.Contains(d.BlobName))
                .ToDictionaryAsync(d => d.BlobName, d => d.Status, ct);

            foreach (var name in old)
            {
                // No document: the orphan job (cleanup 2) handles it.
                if (!statuses.TryGetValue(name, out var status)) continue;

                // Still being processed. Never touch it.
                if (DocumentStatuses.Processing.Contains(status)) continue;

                // Clean document: delete the quarantine copy only if the clean copy really exists.
                if (status == DocumentStatus.Clean &&
                    await _blobs.GetBlobInfoAsync(BlobArea.Clean, name, ct) is null)
                {
                    _logger.LogError(
                        "{BlobName} is Clean in the database but missing in the clean container. Quarantine copy kept.",
                        name);
                    continue;
                }

                await _blobs.DeleteAsync(BlobArea.Quarantine, name, ct);
            }
        }
    }
}