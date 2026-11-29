using Azure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Persistence;
using Uploads.Tests.Support;
using Xunit;

namespace Uploads.Tests.Jobs;

public class ScanJobTests : IDisposable
{
    private const long Size = 1000;
    private const string ETag = "etag-1";

    private readonly TestDb _testDb = new();
    private readonly UploadsDbContext _db;
    private readonly IBlobStorage _blobs = Substitute.For<IBlobStorage>();
    private readonly IMalwareScanner _scanner = Substitute.For<IMalwareScanner>();
    private readonly IJobQueue _queue = Substitute.For<IJobQueue>();
    private readonly ScanJob _sut;

    public ScanJobTests()
    {
        _db = _testDb.NewContext();
        var finisher = new DocumentFinisher(_db, _queue, new FakeTimeProvider(Seed.Now));
        _sut = new ScanJob(_db, _blobs, _scanner, finisher, NullLogger<ScanJob>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
        _testDb.Dispose();
    }

    private async Task<JobDocument> SeedAsync(DocumentStatus status = DocumentStatus.Uploaded)
    {
        var job = Seed.NewJob();
        var doc = job.AddDocument(status, Size, etag: ETag, uploadedAtUtc: Seed.NowUtc);
        await _testDb.SaveAsync(job);
        return doc;
    }

    private void GivenScanResult(JobDocument doc, ScanResult result)
    {
        _scanner.ScanAsync(doc.BlobName, ETag, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(result));
    }

    // ---------- clean file ----------

    [Fact]
    public async Task Run_CleanFile_CopiesToCleanMarksCleanAndDeletesQuarantineCopy()
    {
        var doc = await SeedAsync();
        GivenScanResult(doc, ScanResult.Clean());

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Clean, saved.Status);
        Assert.Null(saved.FailureReason);
        Assert.Equal(Seed.NowUtc, saved.CompletedAtUtc);
        _queue.Received(1).EnqueueNotify(doc.BatchId);

        // Order matters: copy first, then delete the quarantine copy.
        Received.InOrder(() =>
        {
            _blobs.CopyToCleanAsync(doc.BlobName, ETag, Size, Arg.Any<CancellationToken>());
            _blobs.DeleteAsync(BlobArea.Quarantine, doc.BlobName, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Run_DocumentAlreadyScanning_ContinuesWork()
    {
        // This happens when Hangfire retries a job after a crash.
        var doc = await SeedAsync(DocumentStatus.Scanning);
        GivenScanResult(doc, ScanResult.Clean());

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Clean, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Run_QuarantineDeleteFails_DocumentIsStillClean()
    {
        var doc = await SeedAsync();
        GivenScanResult(doc, ScanResult.Clean());
        _blobs.DeleteAsync(BlobArea.Quarantine, doc.BlobName, Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("storage is down"));

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Clean, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Run_DocumentFinishedByAnotherWorkerDuringCopy_KeepsQuarantineCopy()
    {
        var doc = await SeedAsync();
        GivenScanResult(doc, ScanResult.Clean());

        // While we copy, the recovery sweep gives up on this document.
        _blobs.CopyToCleanAsync(doc.BlobName, ETag, Size, Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                using var other = _testDb.NewContext();
                other.JobDocuments
                    .Where(d => d.Id == doc.Id)
                    .ExecuteUpdate(s => s.SetProperty(d => d.Status, DocumentStatus.Failed));

                return Task.CompletedTask;
            });

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Failed, (await _testDb.GetDocumentAsync(doc.Id)).Status);
        await _blobs.DidNotReceive().DeleteAsync(
            Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    // ---------- infected file ----------

    [Fact]
    public async Task Run_InfectedFile_MarksInfectedKeepsFileInQuarantineAndCopiesNothing()
    {
        var doc = await SeedAsync();
        GivenScanResult(doc, ScanResult.Infected("Eicar-Test"));

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Infected, saved.Status);
        Assert.Equal("Malware detected: Eicar-Test", saved.FailureReason);
        _queue.Received(1).EnqueueNotify(doc.BatchId);

        await _blobs.DidNotReceive().CopyToCleanAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<long>(), Arg.Any<CancellationToken>());
        await _blobs.DidNotReceive().DeleteAsync(
            Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    // ---------- storage errors ----------

    [Theory]
    [InlineData(404, "not found")]
    [InlineData(412, "changed after upload")]
    public async Task Run_BlobGoneOrChanged_FailsDocumentWithClearReason(int httpStatus, string expectedText)
    {
        var doc = await SeedAsync();
        _scanner.ScanAsync(doc.BlobName, ETag, Arg.Any<CancellationToken>())
            .ThrowsAsync(new RequestFailedException(httpStatus, "storage said no"));

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Failed, saved.Status);
        Assert.Contains(expectedText, saved.FailureReason);
        _queue.Received(1).EnqueueNotify(doc.BatchId);
    }

    [Fact]
    public async Task Run_TemporaryStorageError_IsRethrownSoHangfireCanRetry()
    {
        var doc = await SeedAsync();
        _scanner.ScanAsync(doc.BlobName, ETag, Arg.Any<CancellationToken>())
            .ThrowsAsync(new RequestFailedException(500, "server error"));

        await Assert.ThrowsAsync<RequestFailedException>(
            () => _sut.RunAsync(doc.Id, CancellationToken.None));

        // Not final: the document stays in processing, so a retry can continue.
        Assert.Equal(DocumentStatus.Scanning, (await _testDb.GetDocumentAsync(doc.Id)).Status);
        _queue.DidNotReceive().EnqueueNotify(Arg.Any<Guid>());
    }

    // ---------- documents that must be ignored ----------

    [Theory]
    [InlineData(DocumentStatus.Pending)]
    [InlineData(DocumentStatus.Uploading)]
    [InlineData(DocumentStatus.Clean)]
    [InlineData(DocumentStatus.Infected)]
    [InlineData(DocumentStatus.Failed)]
    [InlineData(DocumentStatus.Expired)]
    public async Task Run_DocumentNotInProcessing_DoesNothing(DocumentStatus status)
    {
        var doc = await SeedAsync(status);

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        await _scanner.DidNotReceive().ScanAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        Assert.Equal(status, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Run_UnknownDocument_DoesNothing()
    {
        await _sut.RunAsync(Guid.NewGuid(), CancellationToken.None);

        await _scanner.DidNotReceive().ScanAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
