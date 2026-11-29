using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Runtime.CompilerServices;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Core.Uploads;

namespace Uploads.Infrastructure.Storage;

public class AzureBlobStorage : IBlobStorage
{
    private readonly BlobServiceClient _service;
    private readonly BlobStorageOptions _options;
    private readonly TimeProvider _time;
    private readonly bool _useIdentity;
    private ILogger<AzureBlobStorage> _logger;

    private UserDelegationKey? _delegationKey;
    private readonly SemaphoreSlim _keyLock = new(1, 1);

    public AzureBlobStorage(IOptions<BlobStorageOptions> options, TimeProvider time, ILogger<AzureBlobStorage> logger)
    {
        _options = options.Value;
        _time = time;
        _logger = logger;

        if (!string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            _service = new BlobServiceClient(_options.ConnectionString);
        }
        else
        {
            _useIdentity = true;
            _service = new BlobServiceClient(new Uri(_options.AccountUrl!), new DefaultAzureCredential());
        }
    }

    public async Task EnsureContainersAsync(CancellationToken ct)
    {
        try
        {
            var containerNames = new List<string> { _options.QuarentineContainer, _options.CleanContainer };
            foreach (var name in containerNames)
            {
                await _service
                    .GetBlobContainerClient(name)
                    .CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (
            ex is AggregateException ||
            ex is RequestFailedException ||
            ex is HttpRequestException)
        {
            _logger.LogError(ex, "Failed to initiallize Azure Blob Storage Containers");
            throw new InvalidOperationException("Blob Storage is currently unavailable.");
        }

    }

    public async Task EnsureCorsAsync(string[] allowedOrigins, CancellationToken ct)
    {
        var props = (await _service.GetPropertiesAsync(ct)).Value;

        props.Cors = new List<BlobCorsRule>
        {
            new()
            {
                AllowedOrigins  = string.Join(",", allowedOrigins),
                AllowedMethods  = "GET,PUT,OPTIONS",
                AllowedHeaders  = "*",
                ExposedHeaders  = "*",
                MaxAgeInSeconds = 3600
            }
        };

        await _service.SetPropertiesAsync(props, ct);
    }

    public async Task<UploadSas> CreateUploadSasAsync(string blobName, CancellationToken ct)
    {
        var container = _service.GetBlobContainerClient(_options.QuarentineContainer);
        var blob = container.GetBlobClient(blobName);

        var now = _time.GetUtcNow();
        var expires = now.AddMinutes(_options.SasMinutes);

        var sas = new BlobSasBuilder
        {
            BlobContainerName = container.Name,
            BlobName = blobName,
            Resource = "b",
            StartsOn = now.AddMinutes(-5), // small clock skew allowance
            ExpiresOn = expires,
            Protocol = _useIdentity ? SasProtocol.Https : SasProtocol.HttpsAndHttp
        };
        sas.SetPermissions(BlobSasPermissions.Write);  // write only

        Uri url;
        if (_useIdentity)
        {
            var key = await GetDelegationKeyAsync(now, ct);
            url = new BlobUriBuilder(blob.Uri)
            {
                Sas = sas.ToSasQueryParameters(key, _service.AccountName)
            }.ToUri();
        }
        else
        {
            url = blob.GenerateSasUri(sas);
        }

        return new UploadSas(url, expires.UtcDateTime);
    }

    public async Task<IReadOnlyDictionary<int, long>> GetUploadedBlocksAsync(string blobName, CancellationToken ct)
    {
        var result = new Dictionary<int, long>();

        try
        {
            var list = (await QuarantineBlob(blobName)
                .GetBlockListAsync(BlockListTypes.Uncommitted, cancellationToken: ct)).Value;

            foreach (var block in list.UncommittedBlocks)
            {
                if (BlockMath.TryParseBlockId(block.Name, out var index))
                {
                    result[index] = block.Size;
                }
            }
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Blob does not exist yet. No block uploaded so far.
        }

        return result;
    }

    public async Task<CommittedBlob> CommitBlocksAsync(
        string blobName, IReadOnlyList<int> blockIndexes, string contentType, CancellationToken ct)
    {
        var blob = QuarantineBlob(blobName);

        await blob.CommitBlockListAsync(
            blockIndexes.Select(BlockMath.BlockId),
            new CommitBlockListOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
            },
            ct);

        var props = (await blob.GetPropertiesAsync(cancellationToken: ct)).Value;
        return new CommittedBlob(props.ContentLength, props.ETag.ToString());
    }

    // old method, which gets modified below during BackgroundJobs Implementation
    /*public async Task<CommittedBlob?> GetBlobInfoAsync(string blobName, CancellationToken ct)
    {
        try
        {
            var props = (await QuarantineBlob(blobName).GetPropertiesAsync(cancellationToken: ct)).Value;
            return new CommittedBlob(props.ContentLength, props.ETag.ToString());
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }*/

    public Task<CommittedBlob?> GetBlobInfoAsync(string blobName, CancellationToken ct)
    {
        return GetBlobInfoAsync(BlobArea.Quarantine, blobName, ct);
    }

    private BlobContainerClient Container(BlobArea area)
    {
        return _service.GetBlobContainerClient(
            area == BlobArea.Quarantine
                ? _options.QuarentineContainer
                : _options.CleanContainer);
    }

    public async Task<CommittedBlob?> GetBlobInfoAsync(BlobArea area, string blobName, CancellationToken ct)
    {
        try
        {
            var props = (await Container(area).GetBlobClient(blobName).GetPropertiesAsync(cancellationToken: ct)).Value;
            return new CommittedBlob(props.ContentLength, props.ETag.ToString());
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task CopyToCleanAsync(string blobName, string sourceETag, long expectedSize, CancellationToken ct)
    {
        var source = Container(BlobArea.Quarantine).GetBlobClient(blobName);
        var target = Container(BlobArea.Clean).GetBlobClient(blobName);

        // The Etag condition: if the quarantine file changed after the scan, the copy fails
        var copy = await target.StartCopyFromUriAsync(
            source.Uri,
            new BlobCopyFromUriOptions
            {
                SourceConditions = new BlobRequestConditions { IfMatch = new ETag(sourceETag) }
            },
            ct);
        await copy.WaitForCompletionAsync(ct);

        var props = (await target.GetPropertiesAsync(cancellationToken: ct)).Value;
        if (props.ContentLength != expectedSize)
        {
            await target.DeleteIfExistsAsync(cancellationToken: ct);
            throw new InvalidOperationException($"Copied size does not match for {blobName}. ");
        }

    }

    public Task DeleteAsync(BlobArea area, string blobName, CancellationToken ct)
    {
        return Container(area).DeleteBlobIfExistsAsync(blobName, cancellationToken: ct);
    }

    public async IAsyncEnumerable<IReadOnlyList<StoredBlob>> ListPagesAsync(BlobArea area, [EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var page in Container(area).GetBlobsAsync(cancellationToken: ct).AsPages(pageSizeHint: 200))
        {
            yield return page.Values
                .Select(b => new StoredBlob(b.Name, b.Properties.LastModified!.Value.UtcDateTime))
                .ToList();
        }
    }

    public async Task<DownloadSas> CreateDownloadSasAsync(BlobArea Area, string BlobName, TimeSpan Validity, CancellationToken ct)
    {
        var container = Container(Area);
        var blob = container.GetBlobClient(BlobName);
        var now = _time.GetUtcNow();
        var expires = now.Add(Validity);

        var sas = new BlobSasBuilder
        {
            BlobContainerName = container.Name,
            BlobName = BlobName,
            Resource = "b",
            StartsOn = now.AddMinutes(-5),
            ExpiresOn = expires,
            Protocol = SasProtocol.HttpsAndHttp
        };

        sas.SetPermissions(BlobSasPermissions.Read);

        Uri url;

        if (_useIdentity)
        {
            var key = await GetDelegationKeyAsync(now, ct);
            url = new BlobUriBuilder(blob.Uri)
            {
                Sas = sas.ToSasQueryParameters(key, _service.AccountName)
            }.ToUri();

        }
        else
        {
            url = blob.GenerateSasUri(sas);
        }

        return new DownloadSas(url, expires.UtcDateTime);
    }

    private BlockBlobClient QuarantineBlob(string blobName)
    {
        return _service.GetBlobContainerClient(_options.QuarentineContainer).GetBlockBlobClient(blobName);
    }

    // Delegation key is cached. Asking Azure AD on every request would be slow.
    private async Task<UserDelegationKey> GetDelegationKeyAsync(DateTimeOffset now, CancellationToken ct)
    {
        var needUntil = now.AddMinutes(_options.SasMinutes + 5);
        if (_delegationKey is not null && _delegationKey.SignedExpiresOn > needUntil)
            return _delegationKey;

        await _keyLock.WaitAsync(ct);
        try
        {
            if (_delegationKey is not null && _delegationKey.SignedExpiresOn > needUntil)
            {
                return _delegationKey;
            }

            _delegationKey = (await _service.GetUserDelegationKeyAsync(now.AddMinutes(-5), now.AddHours(1), ct)).Value;
            return _delegationKey;
        }
        finally
        {
            _keyLock.Release();
        }
    }
}