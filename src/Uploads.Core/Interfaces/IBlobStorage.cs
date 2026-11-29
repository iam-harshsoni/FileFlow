namespace Uploads.Core.Interfaces;

public record UploadSas(Uri Url, DateTime ExpiresAtUtc);

public record CommittedBlob(long SizeBytes, string ETag);

public record StoredBlob(string Name, DateTime LastModifiedUtc);

public record DownloadSas(Uri Url, DateTime ExpiresAtUtc);

public enum BlobArea { Quarantine, Clean };

public interface IBlobStorage
{
    Task EnsureContainersAsync(CancellationToken ct);

    // Development only. In Azure, set CORS on the storage account (portal or IaC).
    Task EnsureCorsAsync(string[] allowedOrigins, CancellationToken ct);

    // Write-only, single blob, short lived.
    Task<UploadSas> CreateUploadSasAsync(string blobName, CancellationToken ct);

    // Block index -> size, for blocks uploaded but not committed yet.
    Task<IReadOnlyDictionary<int, long>> GetUploadedBlocksAsync(string blobName, CancellationToken ct);

    Task<CommittedBlob> CommitBlocksAsync(string blobName, IReadOnlyList<int> blockIndexes, string contentType, CancellationToken ct);

    // Null if the blob does not exist in quarantine.
    Task<CommittedBlob?> GetBlobInfoAsync(string blobName, CancellationToken ct);

    Task<CommittedBlob?> GetBlobInfoAsync(BlobArea area, string blobName, CancellationToken ct);

    Task CopyToCleanAsync(string blobName, string sourceETag, long expectedSize, CancellationToken ct);
    Task DeleteAsync(BlobArea area, string blobName, CancellationToken ct);

    IAsyncEnumerable<IReadOnlyList<StoredBlob>> ListPagesAsync(BlobArea area, CancellationToken ct);

    Task<DownloadSas> CreateDownloadSasAsync(BlobArea area, string blobName, TimeSpan time, CancellationToken ct);
}