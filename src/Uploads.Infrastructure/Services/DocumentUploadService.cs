using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Uploads.Core.Contracts.Documents;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Extensions;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Core.Uploads;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Services;

public class DocumentUploadService : IDocumentUploadService
{
    private static readonly DocumentStatus[] AlreadyUploaded =
    {
        DocumentStatus.Uploaded, DocumentStatus.Scanning, DocumentStatus.Clean
    };

    private readonly UploadsDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IBlobStorage _blobs;
    private readonly IJobQueue _queue;
    private readonly TimeProvider _time;
    private readonly BlobStorageOptions _blobOptions;
    private readonly CleanupOptions _cleanup;

    public DocumentUploadService(
        UploadsDbContext db,
        ICurrentUser currentUser,
        IBlobStorage blobs,
        IJobQueue queue,
        TimeProvider time,
        IOptions<BlobStorageOptions> blobOptions,
        IOptions<CleanupOptions> cleanup)
    {
        _db = db;
        _currentUser = currentUser;
        _blobs = blobs;
        _queue = queue;
        _time = time;
        _blobOptions = blobOptions.Value;
        _cleanup = cleanup.Value;
    }

    public async Task<UploadSessionResponse> StartAsync(Guid documentId, CancellationToken ct)
    {
        var doc        = await GetOwnedAsync(documentId, ct);
        var blockSize  = _blobOptions.BlockSizeBytes;
        var blockCount = BlockMath.BlockCount(doc.SizeBytes, blockSize);

        // Crash happened after upload finished. Nothing to do for the client.
        if (AlreadyUploaded.Contains(doc.Status))
        {
            return new UploadSessionResponse(doc.Id, doc.Status, null, null, blockSize, blockCount, Array.Empty<int>());
        }

        EnsureCanUpload(doc);

        var uploaded = await _blobs.GetUploadedBlocksAsync(doc.BlobName, ct);

        // Count a block as done only if its size is exactly what we expect.
        var doneBlocks = uploaded
            .Where(kv => kv.Key < blockCount &&
                kv.Value == BlockMath.ExpectedBlockSize(doc.SizeBytes, blockSize, kv.Key))
            .Select(kv => kv.Key)
            .OrderBy(i => i)
            .ToArray();

        var sas = await _blobs.CreateUploadSasAsync(doc.BlobName, ct);

        // Conditional update: never overwrite a status set by someone else (cleanup job).
        await _db.JobDocuments
            .Where(d => d.Id == doc.Id && d.Status == DocumentStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DocumentStatus.Uploading), ct);

        var result = new UploadSessionResponse(doc.Id,
            DocumentStatus.Uploading,
            sas.Url.ToString(),
            sas.ExpiresAtUtc,
            blockSize,
            blockCount,
            doneBlocks);

        return result;
    }

    public async Task<CompletedUploadResponse> CompleteAsync(Guid documentId, CancellationToken ct)
    {
        var doc = await GetOwnedAsync(documentId, ct);

        // Called twice? Same answer, no second worker.
        if (AlreadyUploaded.Contains(doc.Status))
        {
            return new CompletedUploadResponse(doc.Id, doc.Status);
        }

        EnsureCanUpload(doc);

        var blockSize = _blobOptions.BlockSizeBytes;
        var blockCount = BlockMath.BlockCount(doc.SizeBytes, blockSize);
        var uploaded = await _blobs.GetUploadedBlocksAsync(doc.BlobName, ct);

        var missing = Enumerable.Range(0, blockCount)
            .Where(i => !uploaded.TryGetValue(i, out var size) ||
                size != BlockMath.ExpectedBlockSize(doc.SizeBytes, blockSize, i))
            .Count();

        CommittedBlob? committed = null;

        if (missing > 0)
        {
            // Maybe an earlier call already committed the blob and crashed before saving to DB.
            var existing = await _blobs.GetBlobInfoAsync(doc.BlobName, ct);
            if (existing is null || existing.SizeBytes != doc.SizeBytes)
            {
                throw BusinessRuleException.BadRequest($"{missing} block(s) are missing. Please resume the upload.");
            }

            committed = existing;
        }

        committed ??= await _blobs.CommitBlocksAsync(
            doc.BlobName, Enumerable.Range(0, blockCount).ToList(), doc.ContentType, ct);

        if (committed.SizeBytes != doc.SizeBytes)
        {
            throw BusinessRuleException.BadRequest("Uploaded file size does not match.");
        }

        var now = _time.GetUtcNow().UtcDateTime;

        var changed = await _db.JobDocuments
            .Where(d => d.Id == doc.Id &&
                (d.Status == DocumentStatus.Pending || d.Status == DocumentStatus.Uploading))
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.Status, DocumentStatus.Uploaded)
                .SetProperty(d => d.UploadedAtUtc, now)
                .SetProperty(d => d.BlobETag, committed.ETag), ct);

        // DB is saved first, then the worker is queued. Worker always finds the row.
        if (changed == 1)
        {
            _queue.EnqueueVerify(doc.Id);
        }

        return new CompletedUploadResponse(doc.Id, DocumentStatus.Uploaded);
    }

    public async Task<List<PendingDocumentDto>> GetPendingAsync(CancellationToken ct)
    {
        var userId = _currentUser.UserId;
        var since = _time.GetUtcNow().UtcDateTime.AddHours(-_cleanup.QuarantineRetentionHours);

        return await _db.JobDocuments
            .AsNoTracking()
            .Where(d => d.Job.CreatedByUserId == userId &&
                d.CreatedAtUtc > since &&
                (d.Status == DocumentStatus.Pending || d.Status == DocumentStatus.Uploading))
            .OrderBy(d => d.CreatedAtUtc)
            .Select(d => new PendingDocumentDto(
                d.Id, d.JobId, d.Job.JobNo, d.BatchId,
                d.FileName, d.ContentType, d.SizeBytes, d.Status))
            .ToListAsync(ct);
    }

    private async Task<JobDocument> GetOwnedAsync(Guid documentId, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        var doc = await _db.JobDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.Job.CreatedByUserId == userId, ct);

        return doc ?? throw BusinessRuleException.NotFound("Document not found.");
    }

    private void EnsureCanUpload(JobDocument doc)
    {
        if (doc.Status is not (DocumentStatus.Pending or DocumentStatus.Uploading))
        {
            throw BusinessRuleException.Conflict($"This file is {doc.Status}. Please upload it again as a new file.");
        }

        var age = _time.GetUtcNow().UtcDateTime - doc.CreatedAtUtc;
        if (age > TimeSpan.FromHours(_cleanup.QuarantineRetentionHours))
        {
            throw BusinessRuleException.Conflict("Upload window has expired. Please upload the file again.");
        }
    }
}