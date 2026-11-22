using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Jobs;

// Runs every 5 minutes. Fixes anything that got stuck.
public class RecoverySweepJob
{
    private readonly UploadsDbContext _db;
    private readonly IJobQueue _queue;
    private readonly DocumentFinisher _finisher;
    private readonly TimeProvider _time;
    private readonly WorkerOptions _options;

    public RecoverySweepJob(UploadsDbContext db, IJobQueue queue, DocumentFinisher finisher, TimeProvider time, IOptions<WorkerOptions> options)
    {
        _db = db;
        _queue = queue;
        _finisher = finisher;
        _time = time;
        _options = options.Value;
    }

    [Queue("maintenance")]
    public async Task RunAsync(CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var stuckBefore = now.AddMinutes(-_options.StuckAfterMinutes);
        var giveUpBefore = now.AddMinutes(-_options.GiveUpAfterMinutes);
        var processing = DocumentStatuses.Processing;
        var final = DocumentStatuses.Final;

        // 1. Too old: give up and tell the user.
        var tooOld = await _db.JobDocuments
            .Where(d => processing.Contains(d.Status) && d.UploadedAtUtc < giveUpBefore)
            .Select(d => d.Id).Take(500).ToListAsync(ct);

        foreach (var id in tooOld)
        {
            await _finisher.FinishAsync(
                id, processing, DocumentStatus.Failed,
                "Processing took too long. Please upload the file again.", ct);
        }

        // 2. Uploaded, but the verify job never ran (for example the app stopped before queueing it).
        var lost = await _db.JobDocuments
            .Where(d => d.Status == DocumentStatus.Uploaded
                     && d.UploadedAtUtc < stuckBefore
                     && d.UploadedAtUtc >= giveUpBefore)
            .Select(d => d.Id).Take(500).ToListAsync(ct);

        foreach (var id in lost)
        {
            _queue.EnqueueVerify(id);
        }

        // 3. All files of a batch are finished, but the summary was never sent.
        var unsent = await _db.JobDocuments
            .Where(d => final.Contains(d.Status)
                     && d.NotifiedAtUtc == null
                     && d.CompletedAtUtc < now.AddMinutes(-5)
                     && d.CompletedAtUtc > now.AddHours(-48)
                     && !_db.JobDocuments.Any(o => o.BatchId == d.BatchId && !final.Contains(o.Status)))
            .Select(d => d.BatchId).Distinct().Take(500).ToListAsync(ct);

        foreach (var batchId in unsent)
        {
            _queue.EnqueueNotify(batchId);
        }
    }
}