using Microsoft.Extensions.Logging;
using Uploads.Core.Interfaces;

namespace Uploads.Infrastructure.Scanning;

// DEVELOPMENT ONLY. Says every file is clean. later replaces it with YARA.
// It is registered only in Development. In production, without a real scanner,
// the scan job fails and nothing is ever moved to the clean container.
public class DevAllowAllScanner : IMalwareScanner
{
    private readonly ILogger<DevAllowAllScanner> _logger;

    public DevAllowAllScanner(ILogger<DevAllowAllScanner> logger)
    {
        _logger = logger;
    }

    public Task<ScanResult> ScanAsync(string blobName, string eTag, CancellationToken ct)
    {
        _logger.LogWarning("DEV scanner: {BlobName} was NOT scanned.", blobName);
        return Task.FromResult(ScanResult.Clean());
    }
}