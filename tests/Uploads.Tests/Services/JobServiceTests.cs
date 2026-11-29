using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Uploads.Core.Contracts.Jobs;
using Uploads.Core.Enums;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure.Persistence;
using Uploads.Infrastructure.Services;
using Uploads.Tests.Support;
using Xunit;

namespace Uploads.Tests.Services;

public class JobServiceTests : IDisposable
{
    private readonly TestDb _testDb = new();
    private readonly UploadsDbContext _db;
    private readonly FakeCurrentUser _user = new("user-1");
    private readonly FakeTimeProvider _time = new(Seed.Now);
    private readonly IBlobStorage _blobs = Substitute.For<IBlobStorage>();
    private readonly JobService _sut;

    public JobServiceTests()
    {
        _db = _testDb.NewContext();

        var options = new UploadOptions
        {
            MaxFileSizeBytes = 1_000_000,
            MaxFilesPerSubmit = 3,
            AllowedExtensions = [".pdf", ".png"]
        };

        _sut = new JobService(_db, _user, _time, Options.Create(options), _blobs);
    }

    public void Dispose()
    {
        _db.Dispose();
        _testDb.Dispose();
    }

    // ---------- helpers ----------

    private static CreateJobFileRequestDto FileDto(
        string clientRef = "c1",
        string fileName = "invoice.pdf",
        string? contentType = "application/pdf",
        long size = 1000,
        DocumentType? type = DocumentType.Invoice)
    {
        return new CreateJobFileRequestDto
        {
            ClientRef = clientRef,
            FileName = fileName,
            ContentType = contentType,
            SizeBytes = size,
            DocumentType = type
        };
    }

    private static CreateJobRequestDto Request(string jobNo, string party, params CreateJobFileRequestDto[] files)
    {
        return new CreateJobRequestDto { JobNo = jobNo, PartyName = party, Files = files.ToList() };
    }

    private static CreateJobRequestDto Request(params CreateJobFileRequestDto[] files)
    {
        return Request("JOB-1", "Acme", files);
    }

    private static UpdateJobRequestDto UpdateRequest(string party, params CreateJobFileRequestDto[] files)
    {
        return new UpdateJobRequestDto { PartyName = party, Files = files.ToList() };
    }

    // ---------- CreateAsync ----------

    [Fact]
    public async Task Create_ValidRequest_SavesJobAndPendingDocuments()
    {
        var request = Request(
            FileDto("c1", "invoice.pdf", "application/pdf", 500, DocumentType.Invoice),
            FileDto("c2", "photo.png", null, 700, DocumentType.Other));

        var result = await _sut.CreateAsync(request, CancellationToken.None);

        Assert.Equal("JOB-1", result.JobNo);
        Assert.Equal(new[] { "c1", "c2" }, result.Documents.Select(d => d.ClientRef));
        Assert.All(result.Documents, d => Assert.Equal(DocumentStatus.Pending, d.DocumentStatus));

        await using var db = _testDb.NewContext();
        var job = await db.Jobs.Include(j => j.Documents).SingleAsync();

        Assert.Equal(result.JobId, job.Id);
        Assert.Equal("user-1", job.CreatedByUserId);
        Assert.Equal(Seed.NowUtc, job.CreatedAtUtc);
        Assert.All(job.Documents, d => Assert.Equal(DocumentStatus.Pending, d.Status));
        Assert.All(job.Documents, d => Assert.Equal(result.BatchId, d.BatchId));

        var png = job.Documents.Single(d => d.FileName == "photo.png");
        Assert.Equal("application/octet-stream", png.ContentType);   // empty type gets a default
        Assert.Equal(DocumentType.Other, png.DocumentType);
        Assert.Equal(700, png.SizeBytes);
        Assert.Equal($"Job/{job.Id}/{png.Id}/photo.png", png.BlobName);
    }

    [Fact]
    public async Task Create_TrimsJobNoAndPartyName()
    {
        var result = await _sut.CreateAsync(Request("  JOB-7  ", "  Acme Ltd  "), CancellationToken.None);

        Assert.Equal("JOB-7", result.JobNo);

        await using var db = _testDb.NewContext();
        var job = await db.Jobs.SingleAsync();
        Assert.Equal("JOB-7", job.JobNo);
        Assert.Equal("Acme Ltd", job.PartyName);
    }

    [Theory]
    [InlineData("..\\..\\invoice.pdf", "invoice.pdf")]
    [InlineData("C:\\temp\\invoice.pdf", "invoice.pdf")]
    [InlineData("/var/tmp/invoice.pdf", "invoice.pdf")]
    [InlineData("  invoice.pdf  ", "invoice.pdf")]
    [InlineData("inv\u0001oice.pdf", "invoice.pdf")]
    public async Task Create_CleansFileName(string sent, string expected)
    {
        var result = await _sut.CreateAsync(Request(FileDto(fileName: sent)), CancellationToken.None);

        Assert.Equal(expected, result.Documents.Single().FileName);
    }

    [Fact]
    public async Task Create_UpperCaseExtension_IsAllowed()
    {
        var result = await _sut.CreateAsync(Request(FileDto(fileName: "INVOICE.PDF")), CancellationToken.None);

        Assert.Single(result.Documents);
    }

    [Fact]
    public async Task Create_JobNoAlreadyExists_ThrowsConflict()
    {
        await _testDb.SaveAsync(Seed.NewJob(jobNo: "JOB-1"));

        var ex = await Rule.ThrowsAsync(409, () => _sut.CreateAsync(Request(), CancellationToken.None));

        Assert.Contains("JOB-1", ex.Message);
    }

    [Fact]
    public async Task Create_JobNoAlreadyExistsAfterTrim_ThrowsConflict()
    {
        await _testDb.SaveAsync(Seed.NewJob(jobNo: "JOB-1"));

        await Rule.ThrowsAsync(409, () => _sut.CreateAsync(Request("  JOB-1  ", "Acme"), CancellationToken.None));
    }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("readme")]            // no extension
    [InlineData("archive.pdf.exe")]   // only the last extension counts
    public async Task Create_ExtensionNotAllowed_ThrowsBadRequest(string fileName)
    {
        var ex = await Rule.ThrowsAsync(400,
            () => _sut.CreateAsync(Request(FileDto(fileName: fileName)), CancellationToken.None));

        Assert.Contains("not allowed", ex.Message);
    }

    [Fact]
    public async Task Create_FileNameEmptyAfterCleaning_ThrowsBadRequest()
    {
        await Rule.ThrowsAsync(400,
            () => _sut.CreateAsync(Request(FileDto(fileName: "some-folder/")), CancellationToken.None));
    }

    [Fact]
    public async Task Create_MaxFilesAllowed_IsAccepted()
    {
        var request = Request(FileDto("c1"), FileDto("c2"), FileDto("c3"));

        var result = await _sut.CreateAsync(request, CancellationToken.None);

        Assert.Equal(3, result.Documents.Count);
    }

    [Fact]
    public async Task Create_TooManyFiles_ThrowsBadRequest()
    {
        var request = Request(FileDto("c1"), FileDto("c2"), FileDto("c3"), FileDto("c4"));

        var ex = await Rule.ThrowsAsync(400, () => _sut.CreateAsync(request, CancellationToken.None));

        Assert.Contains("at most 3", ex.Message);
    }

    [Fact]
    public async Task Create_DuplicateClientRef_ThrowsBadRequest()
    {
        var request = Request(FileDto("same"), FileDto("same", "other.pdf"));

        await Rule.ThrowsAsync(400, () => _sut.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Create_FileExactlyMaxSize_IsAccepted()
    {
        var result = await _sut.CreateAsync(Request(FileDto(size: 1_000_000)), CancellationToken.None);

        Assert.Single(result.Documents);
    }

    [Fact]
    public async Task Create_FileLargerThanMax_ThrowsBadRequest()
    {
        await Rule.ThrowsAsync(400,
            () => _sut.CreateAsync(Request(FileDto(size: 1_000_001)), CancellationToken.None));
    }

    [Fact]
    public async Task Create_WhenValidationFails_SavesNothing()
    {
        await Assert.ThrowsAsync<Uploads.Core.Extensions.BusinessRuleException>(
            () => _sut.CreateAsync(Request(FileDto(fileName: "virus.exe")), CancellationToken.None));

        await using var db = _testDb.NewContext();
        Assert.Equal(0, await db.Jobs.CountAsync());
        Assert.Equal(0, await db.JobDocuments.CountAsync());
    }

    // ---------- GetAllJobsAsync ----------

    [Fact]
    public async Task GetAll_ReturnsOnlyOwnJobs_NewestFirst_WithDocumentCount()
    {
        var older = Seed.NewJob(createdAtUtc: Seed.NowUtc.AddDays(-2));
        older.AddDocument();
        older.AddDocument();
        var newer = Seed.NewJob(createdAtUtc: Seed.NowUtc.AddDays(-1));
        var foreign = Seed.NewJob("someone-else");
        await _testDb.SaveAsync(older, newer, foreign);

        var result = await _sut.GetAllJobsAsync(new JobQueryParameters(null), CancellationToken.None);

        Assert.Equal(new[] { newer.Id, older.Id }, result.Select(r => r.Id));
        Assert.Equal(new[] { 0, 2 }, result.Select(r => r.TotalDocuments));
    }

    [Theory]
    [InlineData("Beta", "JOB-200")]
    [InlineData("  Beta  ", "JOB-200")]   // search is trimmed
    [InlineData("JOB-1", "JOB-100")]
    public async Task GetAll_Search_MatchesJobNoOrPartyName(string search, string expectedJobNo)
    {
        await _testDb.SaveAsync(
            Seed.NewJob(jobNo: "JOB-100", partyName: "Alpha Traders"),
            Seed.NewJob(jobNo: "JOB-200", partyName: "Beta Logistics"));

        var result = await _sut.GetAllJobsAsync(new JobQueryParameters(search), CancellationToken.None);

        Assert.Equal(expectedJobNo, Assert.Single(result).JobNo);
    }

    // ---------- GetById ----------

    [Fact]
    public async Task GetById_ReturnsJobWithDocumentsNewestFirst()
    {
        var job = Seed.NewJob(jobNo: "JOB-5", partyName: "Acme");
        job.AddDocument(DocumentStatus.Clean, 100, Seed.NowUtc.AddHours(-2), fileName: "old.pdf");
        job.AddDocument(DocumentStatus.Pending, 200, Seed.NowUtc.AddHours(-1), fileName: "new.pdf");
        await _testDb.SaveAsync(job);

        var result = await _sut.GetById(job.Id, CancellationToken.None);

        Assert.Equal("JOB-5", result.JobNo);
        Assert.Equal(new[] { "new.pdf", "old.pdf" }, result.Documents.Select(d => d.FileName));
        Assert.Equal("Invoice", result.Documents[0].DocumentType);
        Assert.Equal(DocumentStatus.Pending, result.Documents[0].Status);
    }

    [Fact]
    public async Task GetById_JobOfAnotherUser_ThrowsNotFound()
    {
        var job = Seed.NewJob("someone-else");
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(404, () => _sut.GetById(job.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetById_UnknownJob_ThrowsNotFound()
    {
        await Rule.ThrowsAsync(404, () => _sut.GetById(Guid.NewGuid(), CancellationToken.None));
    }

    // ---------- UpdateAsync ----------

    [Fact]
    public async Task Update_ChangesPartyNameAndAddsNewDocumentsInNewBatch()
    {
        var job = Seed.NewJob(jobNo: "JOB-9", partyName: "Old Name");
        await _testDb.SaveAsync(job);

        var result = await _sut.UpdateAsync(
            job.Id, UpdateRequest("  New Name  ", FileDto("c1", "extra.pdf")), CancellationToken.None);

        Assert.Equal("JOB-9", result.JobNo);
        Assert.Equal("extra.pdf", Assert.Single(result.Documents).FileName);

        await using var db = _testDb.NewContext();
        var saved = await db.Jobs.Include(j => j.Documents).SingleAsync();
        Assert.Equal("New Name", saved.PartyName);

        var doc = Assert.Single(saved.Documents);
        Assert.Equal(DocumentStatus.Pending, doc.Status);
        Assert.Equal(result.BatchId, doc.BatchId);
        Assert.Equal($"Job/{job.Id}/{doc.Id}/extra.pdf", doc.BlobName);
    }

    [Fact]
    public async Task Update_JobOfAnotherUser_ThrowsNotFoundAndChangesNothing()
    {
        var job = Seed.NewJob("someone-else", partyName: "Old Name");
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(404,
            () => _sut.UpdateAsync(job.Id, UpdateRequest("Hacked"), CancellationToken.None));

        await using var db = _testDb.NewContext();
        Assert.Equal("Old Name", (await db.Jobs.SingleAsync()).PartyName);
    }

    [Fact]
    public async Task Update_BlankPartyName_ThrowsBadRequest()
    {
        var job = Seed.NewJob();
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(400,
            () => _sut.UpdateAsync(job.Id, UpdateRequest("   "), CancellationToken.None));
    }

    [Fact]
    public async Task Update_InvalidFile_ThrowsBadRequestAndKeepsOldPartyName()
    {
        var job = Seed.NewJob(partyName: "Old Name");
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(400,
            () => _sut.UpdateAsync(job.Id, UpdateRequest("New Name", FileDto(fileName: "virus.exe")), CancellationToken.None));

        await using var db = _testDb.NewContext();
        Assert.Equal("Old Name", (await db.Jobs.SingleAsync()).PartyName);
    }

    // ---------- GetDocumentViewUrlAsync ----------

    [Fact]
    public async Task GetDocumentViewUrl_CleanDocument_ReturnsFiveMinuteDownloadSas()
    {
        var job = Seed.NewJob();
        var doc = job.AddDocument(DocumentStatus.Clean);
        await _testDb.SaveAsync(job);

        var expires = Seed.NowUtc.AddMinutes(5);
        _blobs.CreateDownloadSasAsync(BlobArea.Clean, doc.BlobName, TimeSpan.FromMinutes(5), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new DownloadSas(new Uri("https://blob.test/download?sig=xyz"), expires)));

        var result = await _sut.GetDocumentViewUrlAsync(job.Id, doc.Id, CancellationToken.None);

        Assert.Equal("https://blob.test/download?sig=xyz", result.Url);
        Assert.Equal(expires, result.ExpiresAt.UtcDateTime);
    }

    [Theory]
    [InlineData(DocumentStatus.Pending)]
    [InlineData(DocumentStatus.Uploading)]
    [InlineData(DocumentStatus.Uploaded)]
    [InlineData(DocumentStatus.Scanning)]
    [InlineData(DocumentStatus.Infected)]
    [InlineData(DocumentStatus.Failed)]
    [InlineData(DocumentStatus.Expired)]
    public async Task GetDocumentViewUrl_NotCleanDocument_ThrowsBadRequestAndCreatesNoSas(DocumentStatus status)
    {
        var job = Seed.NewJob();
        var doc = job.AddDocument(status);
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(400, () => _sut.GetDocumentViewUrlAsync(job.Id, doc.Id, CancellationToken.None));

        await _blobs.DidNotReceive().CreateDownloadSasAsync(
            Arg.Any<BlobArea>(), Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetDocumentViewUrl_DocumentOfAnotherUser_ThrowsNotFound()
    {
        var job = Seed.NewJob("someone-else");
        var doc = job.AddDocument(DocumentStatus.Clean);
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(404, () => _sut.GetDocumentViewUrlAsync(job.Id, doc.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetDocumentViewUrl_DocumentFromDifferentJob_ThrowsNotFound()
    {
        var job = Seed.NewJob();
        var doc = job.AddDocument(DocumentStatus.Clean);
        await _testDb.SaveAsync(job);

        await Rule.ThrowsAsync(404, () => _sut.GetDocumentViewUrlAsync(Guid.NewGuid(), doc.Id, CancellationToken.None));
    }
}
