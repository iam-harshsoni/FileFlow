using Uploads.Core.Enums;

namespace Uploads.Core.Contracts.Documents
{
    // SasUrl is null when the file is already uploaded. Client should skip it
    public record UploadSessionResponse(
        Guid DocumentId,
        DocumentStatus Status,
        string? SasUrl,
        DateTime? SasExpiredAtUtc,
        int BlockSizeBytes,
        int BlockCount,
        int[] UploadedBlocks);

    public record CompletedUploadResponse(Guid DocumentId, DocumentStatus Status);

    public record PendingDocumentDto(
        Guid DocumentId,
        Guid JobId,
        string JobNo,
        Guid BatchId,
        string FileName,
        string ContetType,
        long SizeBytes,
        DocumentStatus Status);

    public record DocumentViewResponseDto(string Url, DateTime ExpiresAtUtc);
}
