using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure.Persistence;
using Uploads.Infrastructure.Services;
using Uploads.Tests.Support;
using Xunit;

namespace Uploads.Tests.Services;

public class DocumentUploadServiceTests : IDisposable
{
    private const int BlockSize = 4 * 1024 * 1024;

    // 10 MB with 4 MB blocks = 3 blocks: 4 MB, 4 MB, 2 MB.
    private const long TenMb = 10L * 1024 * 1024;

    private static long Mb(int n) => n * 1024L * 1024;

    private readonly TestDb _testDb = new();
    private readonly UploadsDbContext _db;
    private readonly FakeCurrentUser _user = new("user-1");
    private readonly IBlobStorage _blobs = Substitute.For<IBlobStorage>();
    private readonly IJobQueue _queue = Substitute.For<IJobQueue>();
    private readonly FakeTimeProvider _time = new(Seed.Now);
    private readonly DocumentUploadService _sut;

    public DocumentUploadServiceTests()
    {
        _db = _testDb.NewContext();

        _sut = new DocumentUploadService(
            _db, _user, _blobs, _queue, _time,
            Options.Create(new BlobStorageOptions { BlockSizeBytes = BlockSize }),
            Options.Create(new CleanupOptions()));
    }

    public void Dispose()
    {
        _db.Dispose();
        _testDb.Dispose();
    }

    // ---------- helpers ----------

    private async Task<JobDocument> SeedAsync(DocumentStatus status, TimeSpan? age = null, string userId = "user-1")
    {
        var job = Seed.NewJob(userId);
        var doc = job.AddDocument(status, TenMb, Seed.NowUtc - (age ?? TimeSpan.Zero));
        await _testDb.SaveAsync(job);
        return doc;
    }

    private void GivenUploadedBlocks(JobDocument doc, params (int Index, long Size)[] blocks)
    {
        IReadOnlyDictionary<int, long> map = blocks.ToDictionary(b => b.Index, b => b.Size);

        _blobs.GetUploadedBlocksAsync(doc.BlobName, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(map));
    }

    private void GivenUploadSas(JobDocument doc, string url = "https://blob.test/sas?sig=abc")
    {
        _blobs.CreateUploadSasAsync(doc.BlobName, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new UploadSas(new Uri(url), Seed.NowUtc.AddMinutes(15))));
    }

    private void GivenCommitReturns(JobDocument doc, long size, string etag = "etag-1")
    {
        _blobs.CommitBlocksAsync(doc.BlobName, Arg.Any<IReadOnlyList<int>>(), doc.ContentType, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new CommittedBlob(size, etag)));
    }

    private void GivenExistingBlob(JobDocument doc, CommittedBlob? blob)
    {
        _blobs.GetBlobInfoAsync(BlobArea.Quarantine, doc.BlobName, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(blob));
    }

    // ---------- StartAsync ----------

    [Fact]
    public async Task Start_PendingDocument_ReturnsSasAndMovesToUploading()
    {
        var doc = await SeedAsync(DocumentStatus.Pending);
        GivenUploadedBlocks(doc);
        GivenUploadSas(doc);

        var result = await _sut.StartAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Uploading, result.Status);
        Assert.Equal("https://blob.test/sas?sig=abc", result.SasUrl);
        Assert.Equal(3, result.BlockCount);
        Assert.Equal(BlockSize, result.BlockSizeBytes);
        Assert.Empty(result.UploadedBlocks);
        Assert.Equal(DocumentStatus.Uploading, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Start_ResumeUpload_ReturnsOnlyBlocksWithExpectedSize()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc,
            (0, Mb(4)),   // correct
            (1, Mb(1)),   // wrong size, must be uploaded again
            (2, Mb(2)),   // correct last block
            (9, Mb(4)));  // outside the file, ignored
        GivenUploadSas(doc);

        var result = await _sut.StartAsync(doc.Id, CancellationToken.None);

        Assert.Equal(new[] { 0, 2 }, result.UploadedBlocks);
        Assert.Equal(DocumentStatus.Uploading, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Theory]
    [InlineData(DocumentStatus.Uploaded)]
    [InlineData(DocumentStatus.Scanning)]
    [InlineData(DocumentStatus.Clean)]
    public async Task Start_AlreadyUploaded_ReturnsNoSasAndDoesNotTouchStorage(DocumentStatus status)
    {
        var doc = await SeedAsync(status);

        var result = await _sut.StartAsync(doc.Id, CancellationToken.None);

        Assert.Equal(status, result.Status);
        Assert.Null(result.SasUrl);
        Assert.Empty(result.UploadedBlocks);
        await _blobs.DidNotReceive().CreateUploadSasAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(DocumentStatus.Failed)]
    [InlineData(DocumentStatus.Infected)]
    [InlineData(DocumentStatus.Expired)]
    public async Task Start_FinalBadStatus_ThrowsConflict(DocumentStatus status)
    {
        var doc = await SeedAsync(status);

        await Rule.ThrowsAsync(409, () => _sut.StartAsync(doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Start_UploadWindowExpired_ThrowsConflict()
    {
        var doc = await SeedAsync(DocumentStatus.Pending, age: TimeSpan.FromHours(25));

        var ex = await Rule.ThrowsAsync(409, () => _sut.StartAsync(doc.Id, CancellationToken.None));

        Assert.Contains("expired", ex.Message);
    }

    [Fact]
    public async Task Start_ExactlyAtRetentionLimit_IsStillAllowed()
    {
        var doc = await SeedAsync(DocumentStatus.Pending, age: TimeSpan.FromHours(24));
        GivenUploadedBlocks(doc);
        GivenUploadSas(doc);

        var result = await _sut.StartAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Uploading, result.Status);
    }

    [Fact]
    public async Task Start_DocumentOfAnotherUser_ThrowsNotFound()
    {
        var doc = await SeedAsync(DocumentStatus.Pending, userId: "someone-else");

        await Rule.ThrowsAsync(404, () => _sut.StartAsync(doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Start_UnknownDocument_ThrowsNotFound()
    {
        await Rule.ThrowsAsync(404, () => _sut.StartAsync(Guid.NewGuid(), CancellationToken.None));
    }

    // ---------- CompleteAsync ----------

    [Fact]
    public async Task Complete_AllBlocksPresent_CommitsMarksUploadedAndQueuesVerify()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc, (0, Mb(4)), (1, Mb(4)), (2, Mb(2)));
        GivenCommitReturns(doc, TenMb, "etag-1");

        var result = await _sut.CompleteAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Uploaded, result.Status);

        await _blobs.Received(1).CommitBlocksAsync(
            doc.BlobName,
            Arg.Is<IReadOnlyList<int>>(l => l.SequenceEqual(new[] { 0, 1, 2 })),
            "application/pdf",
            Arg.Any<CancellationToken>());

        var saved = await _testDb.GetDocumentAsync(doc.Id);
        Assert.Equal(DocumentStatus.Uploaded, saved.Status);
        Assert.Equal("etag-1", saved.BlobETag);
        Assert.Equal(Seed.NowUtc, saved.UploadedAtUtc);

        _queue.Received(1).EnqueueVerify(doc.Id);
    }

    [Fact]
    public async Task Complete_BlocksMissing_ThrowsBadRequestAndCommitsNothing()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc, (0, Mb(4)));
        GivenExistingBlob(doc, null);

        var ex = await Rule.ThrowsAsync(400, () => _sut.CompleteAsync(doc.Id, CancellationToken.None));

        Assert.Contains("2 block(s) are missing", ex.Message);
        await _blobs.DidNotReceive().CommitBlocksAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        _queue.DidNotReceive().EnqueueVerify(Arg.Any<Guid>());
        Assert.Equal(DocumentStatus.Uploading, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Complete_BlockWithWrongSize_CountsAsMissing()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc, (0, Mb(4)), (1, Mb(3)), (2, Mb(2)));
        GivenExistingBlob(doc, null);

        var ex = await Rule.ThrowsAsync(400, () => _sut.CompleteAsync(doc.Id, CancellationToken.None));

        Assert.Contains("1 block(s) are missing", ex.Message);
    }

    [Fact]
    public async Task Complete_BlobCommittedEarlierBeforeCrash_UsesExistingBlobWithoutCommitAgain()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc);   // nothing uncommitted, because the blob is already committed
        GivenExistingBlob(doc, new CommittedBlob(TenMb, "etag-9"));

        var result = await _sut.CompleteAsync(doc.Id, CancellationToken.None);

        Assert.Equal(DocumentStatus.Uploaded, result.Status);
        await _blobs.DidNotReceive().CommitBlocksAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<int>>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        Assert.Equal("etag-9", (await _testDb.GetDocumentAsync(doc.Id)).BlobETag);
        _queue.Received(1).EnqueueVerify(doc.Id);
    }

    [Fact]
    public async Task Complete_ExistingBlobHasWrongSize_ThrowsBadRequest()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc);
        GivenExistingBlob(doc, new CommittedBlob(TenMb - 1, "etag-9"));

        await Rule.ThrowsAsync(400, () => _sut.CompleteAsync(doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Complete_CommittedSizeDoesNotMatch_ThrowsBadRequest()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc, (0, Mb(4)), (1, Mb(4)), (2, Mb(2)));
        GivenCommitReturns(doc, TenMb + 1);

        var ex = await Rule.ThrowsAsync(400, () => _sut.CompleteAsync(doc.Id, CancellationToken.None));

        Assert.Contains("size does not match", ex.Message);
        _queue.DidNotReceive().EnqueueVerify(Arg.Any<Guid>());
    }

    [Theory]
    [InlineData(DocumentStatus.Uploaded)]
    [InlineData(DocumentStatus.Scanning)]
    [InlineData(DocumentStatus.Clean)]
    public async Task Complete_CalledAgain_ReturnsSameStatusAndQueuesNothing(DocumentStatus status)
    {
        var doc = await SeedAsync(status);

        var result = await _sut.CompleteAsync(doc.Id, CancellationToken.None);

        Assert.Equal(status, result.Status);
        _queue.DidNotReceive().EnqueueVerify(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Complete_AnotherCallWonTheRace_DoesNotQueueVerifyTwice()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading);
        GivenUploadedBlocks(doc, (0, Mb(4)), (1, Mb(4)), (2, Mb(2)));

        // While this call is committing, another call already finished the document.
        _blobs.CommitBlocksAsync(doc.BlobName, Arg.Any<IReadOnlyList<int>>(), doc.ContentType, Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                using var other = _testDb.NewContext();
                other.JobDocuments
                    .Where(d => d.Id == doc.Id)
                    .ExecuteUpdate(s => s.SetProperty(d => d.Status, DocumentStatus.Scanning));

                return Task.FromResult(new CommittedBlob(TenMb, "etag-1"));
            });

        await _sut.CompleteAsync(doc.Id, CancellationToken.None);

        _queue.DidNotReceive().EnqueueVerify(Arg.Any<Guid>());
        Assert.Equal(DocumentStatus.Scanning, (await _testDb.GetDocumentAsync(doc.Id)).Status);
    }

    [Fact]
    public async Task Complete_FailedDocument_ThrowsConflict()
    {
        var doc = await SeedAsync(DocumentStatus.Failed);

        await Rule.ThrowsAsync(409, () => _sut.CompleteAsync(doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Complete_DocumentOfAnotherUser_ThrowsNotFound()
    {
        var doc = await SeedAsync(DocumentStatus.Uploading, userId: "someone-else");

        await Rule.ThrowsAsync(404, () => _sut.CompleteAsync(doc.Id, CancellationToken.None));
    }

    // ---------- GetPendingAsync ----------

    [Fact]
    public async Task GetPending_ReturnsOnlyOwnUnfinishedRecentDocuments_OldestFirst()
    {
        var mine = Seed.NewJob("user-1");
        var newer = mine.AddDocument(DocumentStatus.Pending, TenMb, Seed.NowUtc.AddHours(-1));
        var older = mine.AddDocument(DocumentStatus.Uploading, TenMb, Seed.NowUtc.AddHours(-2));
        mine.AddDocument(DocumentStatus.Uploaded, TenMb, Seed.NowUtc.AddHours(-1));   // already uploaded
        mine.AddDocument(DocumentStatus.Pending, TenMb, Seed.NowUtc.AddHours(-25));   // too old

        var theirs = Seed.NewJob("someone-else");
        theirs.AddDocument(DocumentStatus.Pending, TenMb, Seed.NowUtc.AddHours(-1));  // other user

        await _testDb.SaveAsync(mine, theirs);

        var result = await _sut.GetPendingAsync(CancellationToken.None);

        Assert.Equal(new[] { older.Id, newer.Id }, result.Select(r => r.DocumentId));
    }
}
