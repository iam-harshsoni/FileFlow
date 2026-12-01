using Microsoft.EntityFrameworkCore;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Persistence;
using Uploads.Infrastructure.Services;
using Uploads.Tests.Support;

namespace Uploads.Tests.Services;

public class DocumentManagementServiceTests : IDisposable
{
    private const long Size = 1000;

    private readonly TestDb _testDb = new();
    private readonly UploadsDbContext _db;
    private readonly FakeCurrentUser _user = new("user-1");
    private readonly IBlobStorage _blobs = Substitute.For<IBlobStorage>();
    private readonly DocumentManagementService _sut;

    public DocumentManagementServiceTests()
    {
        _db = _testDb.NewContext();
        _sut = new DocumentManagementService(_db, _user, _blobs);
    }

    public void Dispose()
    {
        _db.Dispose();
        _testDb.Dispose();
    }

    // ---------- helpers ----------

    private async Task<(Job Job, JobDocument Doc)> SeedAsync(DocumentStatus status, string userId = "user-1")
    {
        var job = Seed.NewJob(userId);
        var doc = job.AddDocument(status, Size);
        await _testDb.SaveAsync(job);
        return (job, doc);
    }

    private void GivenCleanBlob(JobDocument doc, CommittedBlob? blob)
    {
        _blobs.GetBlobInfoAsync(BlobArea.Clean, doc.BlobName, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(blob));
    }

    private async Task<bool> DocumentExistsAsync(Guid id)
    {
        await using var db = _testDb.NewContext();
        return await db.JobDocuments.AnyAsync(d => d.Id == id);
    }

    // ---------- GetViewUrlAsync ----------

    [Fact]
    public async Task GetViewUrl_CleanDocument_ReturnsFiveMinuteDownloadLink()
    {
        var (job, doc) = await SeedAsync(DocumentStatus.Clean);
        GivenCleanBlob(doc, new CommittedBlob(Size, "etag-1"));

        var expires = Seed.NowUtc.AddMinutes(5);
        _blobs.CreateDownloadSasAsync(BlobArea.Clean, doc.BlobName, TimeSpan.FromMinutes(5), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new DownloadSas(new Uri("https://blob.test/download?sig=xyz"), expires)));

        var result = await _sut.GetViewUrlAsync(job.Id, doc.Id, CancellationToken.None);

        Assert.Equal("https://blob.test/download?sig=xyz", result.Url);
        Assert.Equal(expires, result.ExpiresAtUtc);
    }

    [Theory]
    [InlineData(DocumentStatus.Pending)]
    [InlineData(DocumentStatus.Uploading)]
    [InlineData(DocumentStatus.Uploaded)]
    [InlineData(DocumentStatus.Scanning)]
    [InlineData(DocumentStatus.Infected)]
    [InlineData(DocumentStatus.Failed)]
    [InlineData(DocumentStatus.Expired)]
    public async Task GetViewUrl_NotCleanDocument_ThrowsBadRequestAndCreatesNoLink(DocumentStatus status)
    {
        var (job, doc) = await SeedAsync(status);

        await Rule.ThrowsAsync(400, () => _sut.GetViewUrlAsync(job.Id, doc.Id, CancellationToken.None));

        await _blobs.DidNotReceive().CreateDownloadSasAsync(
            Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetViewUrl_FileMissingInCleanStorage_ThrowsBadRequest()
    {
        var (job, doc) = await SeedAsync(DocumentStatus.Clean);
        GivenCleanBlob(doc, null);

        await Rule.ThrowsAsync(400, () => _sut.GetViewUrlAsync(job.Id, doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetViewUrl_FileSizeDiffersFromDatabase_ThrowsBadRequest()
    {
        var (job, doc) = await SeedAsync(DocumentStatus.Clean);
        GivenCleanBlob(doc, new CommittedBlob(Size + 1, "etag-1"));

        await Rule.ThrowsAsync(400, () => _sut.GetViewUrlAsync(job.Id, doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetViewUrl_DocumentOfAnotherUser_ThrowsNotFound()
    {
        var (job, doc) = await SeedAsync(DocumentStatus.Clean, userId: "someone-else");

        await Rule.ThrowsAsync(404, () => _sut.GetViewUrlAsync(job.Id, doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetViewUrl_DocumentFromDifferentJob_ThrowsNotFound()
    {
        var (_, doc) = await SeedAsync(DocumentStatus.Clean);

        await Rule.ThrowsAsync(404, () => _sut.GetViewUrlAsync(Guid.NewGuid(), doc.Id, CancellationToken.None));
    }

    // ---------- DeleteAsync ----------

    [Theory]
    [InlineData(DocumentStatus.Clean)]
    [InlineData(DocumentStatus.Infected)]
    [InlineData(DocumentStatus.Failed)]
    [InlineData(DocumentStatus.Expired)]
    public async Task Delete_FinishedDocument_RemovesFilesFromBothContainersAndTheRecord(DocumentStatus status)
    {
        var (job, doc) = await SeedAsync(status);

        await _sut.DeleteAsync(job.Id, doc.Id, CancellationToken.None);

        await _blobs.Received(1).DeleteAsync(BlobArea.Quarantine, doc.BlobName, Arg.Any<CancellationToken>());
        await _blobs.Received(1).DeleteAsync(BlobArea.Clean, doc.BlobName, Arg.Any<CancellationToken>());
        Assert.False(await DocumentExistsAsync(doc.Id));
    }

    [Theory]
    [InlineData(DocumentStatus.Pending)]
    [InlineData(DocumentStatus.Uploading)]
    [InlineData(DocumentStatus.Uploaded)]
    [InlineData(DocumentStatus.Scanning)]
    public async Task Delete_DocumentStillInProgress_ThrowsBadRequestAndKeepsEverything(DocumentStatus status)
    {
        var (job, doc) = await SeedAsync(status);

        await Rule.ThrowsAsync(400, () => _sut.DeleteAsync(job.Id, doc.Id, CancellationToken.None));

        await _blobs.DidNotReceive().DeleteAsync(Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        Assert.True(await DocumentExistsAsync(doc.Id));
    }

    [Fact]
    public async Task Delete_DocumentOfAnotherUser_ThrowsNotFoundAndTouchesNothing()
    {
        var (job, doc) = await SeedAsync(DocumentStatus.Clean, userId: "someone-else");

        await Rule.ThrowsAsync(404, () => _sut.DeleteAsync(job.Id, doc.Id, CancellationToken.None));

        await _blobs.DidNotReceive().DeleteAsync(Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        Assert.True(await DocumentExistsAsync(doc.Id));
    }

    [Fact]
    public async Task Delete_StorageFails_KeepsTheRecordSoUserCanTryAgain()
    {
        var (job, doc) = await SeedAsync(DocumentStatus.Clean);
        _blobs.DeleteAsync(BlobArea.Quarantine, doc.BlobName, Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("storage is down"));

        await Assert.ThrowsAsync<IOException>(() => _sut.DeleteAsync(job.Id, doc.Id, CancellationToken.None));

        Assert.True(await DocumentExistsAsync(doc.Id));
    }
}
