namespace Uploads.Core.Interfaces;

public record UploadSas(Uri Url, DateTime ExpiresAtUtc);

public record CommittedBlob(long SizeBytes, string ETag);

public interface IBlobStorage
{
    Task EnsureContainersAsync(CancellationToken ct);

    // Development only. In Azure, set CORS on the storage account (portal or IaC).
    Task EnsureCorsAsync(string[] allowedOrigins, CancellationToken ct);

    // Write-only, single blob, short lived.
    Task<UploadSas> CreateUploadSasAsync(string blobName, CancellationToken ct);

    // Block index -> size, for blocks uploaded but not committed yet.
    Task<IReadOnlyDictionary<int, long>> GetUploadedBlocksAsync(string blobName, CancellationToken ct);

    Task<CommittedBlob> CommitBlocksAsync(
        string blobName, IReadOnlyList<int> blockIndexes, string contentType, CancellationToken ct);

    // Null if the blob does not exist in quarantine.
    Task<CommittedBlob?> GetBlobInfoAsync(string blobName, CancellationToken ct);
}