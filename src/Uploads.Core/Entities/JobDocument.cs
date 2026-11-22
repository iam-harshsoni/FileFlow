using Uploads.Core.Enums;

namespace Uploads.Core.Entities
{
    public class JobDocument
    {
        public Guid Id { get; set; }
        public Guid JobId { get; set; }
        public Job Job { get; set; } = default!;

        // One form submit = one batch. SignalR summary is sent per batch.
        public Guid BatchId { get; set; }
        public DateTime? NotifiedAtUtc { get; set; }

        public string FileName { get; set; } = default!;
        public string ContentType { get; set; } = default!;
        public long SizeBytes { get; set; }
        public DocumentType DocumentType { get; set; }

        // Same name in quarantine and clean container: {jobId}/{documentId}
        public string BlobName { get; set; } = default!;
        public string? BlobETag { get; set; }

        public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
        public string? FailureReason { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UploadedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
    }
}
