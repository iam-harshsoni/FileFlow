using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Persistence;
using Uploads.Tests.Support;
using Xunit;

namespace Uploads.Tests.Jobs;

public class VerifyJobTests : IDisposable
{
    private const long Size = 1000;
    private const string ETag = "etag-1";

    private readonly TestDb _testDb = new();
    private readonly UploadsDbContext _db;
    private readonly IBlobStorage _blobs = Substitute.For<IBlobStorage>();
    private readonly IJobQueue _queue = Substitute.For<IJobQueue>();
    private readonly VerifyJob _sut;

    public VerifyJobTests()
    {
        _db = _testDb.NewContext();
        var finisher = new DocumentFinisher(_db, _queue, new FakeTimeProvider(Seed.Now));
        _sut = new VerifyJob(_db, _blobs, _queue, finisher);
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

    private void GivenQuarantineBlob(JobDocument doc, CommittedBlob? blob)
    {
        _blobs.GetBlobInfoAsync(BlobArea.Quarantine, doc.BlobName, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(blob));
    }

    [Fact]
    public async Task Run_BlobMatchesDatabase_QueuesScanAndKeepsStatus()
    {
        var doc = await SeedAsync();
        GivenQuarantineBlob(doc, new CommittedBlob(Size, ETag));

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        _queue.Received(1).EnqueueScan(doc.Id);
        Assert.Equal(DocumentStatus.Uploaded, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Run_BlobMissing_FailsDocumentAndDoesNotQueueScan()
    {
        var doc = await SeedAsync();
        GivenQuarantineBlob(doc, null);

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Failed, saved.Status);
        Assert.Contains("not found", saved.FailureReason);
        _queue.Received(1).EnqueueNotify(doc.BatchId);

        // NOTE: this assert fails today. VerifyJob has no "return" after FinishAsync,
        // so it still queues a scan for a document that is already Failed.
        _queue.DidNotReceive().EnqueueScan(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Run_SizeDoesNotMatch_FailsDocumentAndDoesNotQueueScan()
    {
        var doc = await SeedAsync();
        GivenQuarantineBlob(doc, new CommittedBlob(Size + 1, ETag));

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Failed, saved.Status);
        Assert.Contains("size does not match", saved.FailureReason);
        _queue.DidNotReceive().EnqueueScan(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Run_ETagChanged_FailsDocumentAndDoesNotQueueScan()
    {
        var doc = await SeedAsync();
        GivenQuarantineBlob(doc, new CommittedBlob(Size, "another-etag"));

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Failed, saved.Status);
        Assert.Contains("changed after upload", saved.FailureReason);
        _queue.DidNotReceive().EnqueueScan(Arg.Any<Guid>());
    }

    [Theory]
    [InlineData(DocumentStatus.Pending)]
    [InlineData(DocumentStatus.Scanning)]
    [InlineData(DocumentStatus.Clean)]
    [InlineData(DocumentStatus.Failed)]
    public async Task Run_DocumentNotInUploadedStatus_DoesNothing(DocumentStatus status)
    {
        var doc = await SeedAsync(status);

        await _sut.RunAsync(doc.Id, CancellationToken.None);

        await _blobs.DidNotReceive().GetBlobInfoAsync(
            Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        _queue.DidNotReceive().EnqueueScan(Arg.Any<Guid>());
        Assert.Equal(status, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Run_UnknownDocument_DoesNothing()
    {
        await _sut.RunAsync(Guid.NewGuid(), CancellationToken.None);

        _queue.DidNotReceive().EnqueueScan(Arg.Any<Guid>());
    }
}
