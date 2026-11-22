using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

// Cleanup 2. Daily at 12:00am IST.
// Deletes files whose document (and so its Job) no longer exists.
public class OrphanCleanupJob
{
    private readonly UploadsDbContext _db;
    private readonly IBlobStorage _blobs;
    private readonly TimeProvider _time;
    private readonly CleanupOptions _options;
    private readonly ILogger<OrphanCleanupJob> _logger;

    public OrphanCleanupJob(
        UploadsDbContext db, IBlobStorage blobs, TimeProvider time,
        IOptions<CleanupOptions> options, ILogger<OrphanCleanupJob> logger)
    {
        _db = db;
        _blobs = blobs;
        _time = time;
        _options = options.Value;
        _logger = logger;
    }

    [Queue("maintenance")]
    public async Task RunAsync(CancellationToken ct)
    {
        // Safety: an empty database usually means a wrong connection, not that every file is an orphan.
        if (!await _db.JobDocuments.AnyAsync(ct))
        {
            _logger.LogWarning("No documents in the database. Orphan cleanup skipped.");
            return;
        }

        // Grace period: a file that was just uploaded is never touched.
        var olderThan = _time.GetUtcNow().UtcDateTime.AddMinutes(-_options.OrphanGraceMinutes);
        var deleted = 0;

        foreach (var area in new[] { BlobArea.Quarantine, BlobArea.Clean })
        {
            await foreach (var page in _blobs.ListPagesAsync(area, ct))
            {
                var candidates = page
                    .Where(b => b.LastModifiedUtc < olderThan)
                    .Select(b => b.Name).ToList();
                if (candidates.Count == 0) continue;

                var known = await _db.JobDocuments
                    .Where(d => candidates.Contains(d.BlobName))
                    .Select(d => d.BlobName)
                    .ToListAsync(ct);

                foreach (var name in candidates.Except(known))
                {
                    if (deleted >= _options.MaxOrphanDeletesPerRun)
                    {
                        _logger.LogWarning(
                            "Orphan cleanup stopped after {Count} deletes. The rest continues on the next run.", deleted);
                        return;
                    }

                    await _blobs.DeleteAsync(area, name, ct);
                    deleted++;
                }
            }
        }

        _logger.LogInformation("Orphan cleanup deleted {Count} file(s).", deleted);
    }
}