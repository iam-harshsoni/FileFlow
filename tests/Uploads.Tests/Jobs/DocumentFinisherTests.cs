using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Jobs;
using Uploads.Infrastructure.Persistence;
using Uploads.Tests.Support;
using Xunit;

namespace Uploads.Tests.Jobs;

public class DocumentFinisherTests : IDisposable
{
    private readonly TestDb _testDb = new();
    private readonly UploadsDbContext _db;
    private readonly IJobQueue _queue = Substitute.For<IJobQueue>();
    private readonly DocumentFinisher _sut;

    public DocumentFinisherTests()
    {
        _db = _testDb.NewContext();
        _sut = new DocumentFinisher(_db, _queue, new FakeTimeProvider(Seed.Now));
    }

    public void Dispose()
    {
        _db.Dispose();
        _testDb.Dispose();
    }

    private async Task<Uploads.Core.Entities.JobDocument> SeedAsync(DocumentStatus status)
    {
        var job = Seed.NewJob();
        var doc = job.AddDocument(status);
        await _testDb.SaveAsync(job);
        return doc;
    }

    [Fact]
    public async Task Finish_StatusIsInFromList_UpdatesDocumentAndQueuesNotifyForBatch()
    {
        var doc = await SeedAsync(DocumentStatus.Scanning);

        var changed = await _sut.FinishAsync(
            doc.Id, DocumentStatuses.Processing, DocumentStatus.Failed, "something broke", CancellationToken.None);

        Assert.True(changed);

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Failed, saved.Status);
        Assert.Equal("something broke", saved.FailureReason);
        Assert.Equal(Seed.NowUtc, saved.CompletedAtUtc);

        _queue.Received(1).EnqueueNotify(doc.BatchId);
    }

    [Fact]
    public async Task Finish_StatusNotInFromList_ChangesNothingAndQueuesNothing()
    {
        var doc = await SeedAsync(DocumentStatus.Clean);

        var changed = await _sut.FinishAsync(
            doc.Id, DocumentStatuses.Processing, DocumentStatus.Failed, "late failure", CancellationToken.None);

        Assert.False(changed);
        Assert.Equal(DocumentStatus.Clean, (await _testDb.GetDocumentAsync(doc.Id)).Status);
        _queue.DidNotReceive().EnqueueNotify(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Finish_UnknownDocument_ReturnsFalse()
    {
        var changed = await _sut.FinishAsync(
            Guid.NewGuid(), DocumentStatuses.Processing, DocumentStatus.Failed, null, CancellationToken.None);

        Assert.False(changed);
        _queue.DidNotReceive().EnqueueNotify(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Finish_CalledTwice_OnlyFirstCallWinsAndNotifyIsQueuedOnce()
    {
        var doc = await SeedAsync(DocumentStatus.Scanning);

        var first = await _sut.FinishAsync(doc.Id, DocumentStatuses.Processing, DocumentStatus.Clean, null, CancellationToken.None);
        var second = await _sut.FinishAsync(doc.Id, DocumentStatuses.Processing, DocumentStatus.Failed, "x", CancellationToken.None);

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(DocumentStatus.Clean, (await _testDb.GetDocumentAsync(doc.Id)).Status);
        _queue.Received(1).EnqueueNotify(doc.BatchId);
    }
}
