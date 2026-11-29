using Uploads.Core.Entities;
using Uploads.Core.Enums;

namespace Uploads.Tests.Support;

public static class Seed
{
    // Fixed "now" for every test. The same value is given to FakeTimeProvider.
    public static readonly DateTimeOffset Now = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);
    public static DateTime NowUtc => Now.UtcDateTime;

    public static Job NewJob(
        string userId = "user-1",
        string? jobNo = null,
        string partyName = "Test Party",
        DateTime? createdAtUtc = null)
    {
        var id = Guid.NewGuid();

        return new Job
        {
            Id = id,
            JobNo = jobNo ?? $"JOB-{id.ToString("N")[..8]}",
            PartyName = partyName,
            CreatedByUserId = userId,
            CreatedAtUtc = createdAtUtc ?? NowUtc
        };
    }

    public static JobDocument AddDocument(
        this Job job,
        DocumentStatus status = DocumentStatus.Pending,
        long sizeBytes = 10L * 1024 * 1024,
        DateTime? createdAtUtc = null,
        Guid? batchId = null,
        string? etag = null,
        DateTime? uploadedAtUtc = null,
        DateTime? completedAtUtc = null,
        string fileName = "invoice.pdf")
    {
        var id = Guid.NewGuid();

        var doc = new JobDocument
        {
            Id = id,
            JobId = job.Id,
            BatchId = batchId ?? Guid.NewGuid(),
            FileName = fileName,
            ContentType = "application/pdf",
            SizeBytes = sizeBytes,
            DocumentType = DocumentType.Invoice,
            BlobName = $"Job/{job.Id}/{id}/{fileName}",
            BlobETag = etag,
            Status = status,
            CreatedAtUtc = createdAtUtc ?? NowUtc,
            UploadedAtUtc = uploadedAtUtc,
            CompletedAtUtc = completedAtUtc
        };

        job.Documents.Add(doc);
        return doc;
    }
}
