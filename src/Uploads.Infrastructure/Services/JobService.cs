using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Uploads.Core.Contracts.Jobs;
using Uploads.Core.Entities;
using Uploads.Core.Enums;
using Uploads.Core.Extensions;
using Uploads.Core.Interfaces;
using Uploads.Core.Options;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Services;

public class JobService : IJobService
{
    // Blob name: Job/{jobId}/{documentId}/{fileName}
    private const string BlobFolder = "Job";
    private const string DefaultContentType = "application/octet-stream";

    private readonly UploadsDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _time;
    private readonly UploadOptions _options;
    private readonly HashSet<string> _allowedExtensions;
    private readonly IBlobStorage _blobStorage;

    public JobService(UploadsDbContext db, ICurrentUser currentUser, TimeProvider time, IOptions<UploadOptions> options, IBlobStorage blobStorage)
    {
        _db = db;
        _currentUser = currentUser;
        _time = time;
        _options = options.Value;
        _allowedExtensions = new HashSet<string>(_options.AllowedExtensions, StringComparer.OrdinalIgnoreCase);
        _blobStorage = blobStorage;
    }

    public async Task<CreateJobResponseDto> CreateAsync(CreateJobRequestDto request, CancellationToken ct)
    {
        var jobNo = request.JobNo.Trim() ?? throw BusinessRuleException.BadRequest("Job number is required.");
        var partyName = request.PartyName.Trim() ?? throw BusinessRuleException.BadRequest("Party name is required.");
        ValidateFiles(request.Files);

        if (await _db.Jobs.AnyAsync(x => x.JobNo == jobNo, ct))
        {
            throw JobNoExists(jobNo);
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var batchId = Guid.NewGuid();

        var job = new Job
        {
            Id = Guid.NewGuid(),
            JobNo = jobNo,
            PartyName = partyName,
            CreatedAtUtc = now,
            CreatedByUserId = _currentUser.UserId
        };

        _db.Jobs.Add(job);
        var documents = AddDocuments(job.Id, batchId, request.Files);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two users saved the same JobNo at the same time.
            throw JobNoExists(jobNo);
        }

        return new CreateJobResponseDto(Guid.NewGuid(), jobNo, batchId, documents);
    }

    public async Task<UpdateJobResponseDto> UpdateAsync(Guid JobId, UpdateJobRequestDto request, CancellationToken ct)
    {
        var partyName = request.PartyName.Trim() ?? throw BusinessRuleException.BadRequest("Party name is required.");
        ValidateFiles(request.Files);

        var userId = _currentUser.UserId;
        var job = await _db.Jobs.FirstOrDefaultAsync(x => x.Id == JobId && x.CreatedByUserId == userId, ct);

        if (job is null)
        {
            throw BusinessRuleException.NotFound("Job not found.");
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var batchId = Guid.NewGuid();

        job.PartyName = partyName;
        var documents = AddDocuments(job.Id, batchId, request.Files);

        await _db.SaveChangesAsync(ct);

        return new UpdateJobResponseDto(job.Id, job.JobNo, batchId, documents);
    }

    public async Task<List<ListJobResponseDto>> GetAllJobsAsync(JobQueryParameters query, CancellationToken ct)
    {
        var _userId = _currentUser.UserId;
        var q = _db.Jobs.AsNoTracking().AsQueryable().Where(x => x.CreatedByUserId == _userId);

        if (!string.IsNullOrEmpty(query.Search))
        {
            var search = query.Search.Trim();
            q = q.Where(x => x.JobNo.Contains(search) || x.PartyName.Contains(search));
        }

        var list = await q
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ListJobResponseDto(
                x.Id,
                x.JobNo,
                x.PartyName,
                x.Documents.Count))
            .ToListAsync(ct);

        return list;
    }

    public async Task<JobDetailsResponseDto> GetById( JobId, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        var job = await _db.Jobs
            .AsNoTracking()
            .Where(x => x.Id == JobId && x.CreatedByUserId == userId)
            .Select(x => new JobDetailsResponseDto(
                x.Id,
                x.JobNo,
                x.PartyName,
                x.Documents
                    .OrderByDescending(x => x.CreatedAtUtc)
                    .Select(d => new JobDocumentResponseDto(
                            d.Id,
                            d.FileName,
                            d.DocumentType.ToString(),
                            d.SizeBytes,
                            d.Status
                        ))
                    .ToList()
                )).FirstOrDefaultAsync(ct);

        return job ?? throw BusinessRuleException.NotFound("Job not found.");
    }

    public async Task<DocumentViewResponseDto> GetDocumentViewUrlAsync(Guid jobId, Guid documentId, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        var document = await _db.JobDocuments
            .AsNoTracking()
            .Where(d =>
                d.Id == documentId &&
                d.JobId == jobId &&
                d.Job.CreatedByUserId == userId)
            .Select(d => new
            {
                d.BlobName,
                d.Status
            })
            .FirstOrDefaultAsync(ct);

        if (document is null)
        {
            throw BusinessRuleException.NotFound("Document not found.");
        }

        if (document.Status != DocumentStatus.Clean)
        {
            throw BusinessRuleException.BadRequest(
                "Document is not available for viewing.");
        }

        var sas = await _blobStorage.CreateDownloadSasAsync(
            BlobArea.Clean,
            document.BlobName,
            TimeSpan.FromMinutes(5),
            ct);

        return new DocumentViewResponseDto
        {
            Url = sas.Url.ToString(),
            ExpiresAt = sas.ExpiresAtUtc
        };
    }

    // ---------- helpers ----------

    private List<CreatedDocumentDto> AddDocuments(Guid jobId, Guid batchId, List<CreateJobFileRequestDto> files)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var created = new List<CreatedDocumentDto>();

        foreach (var file in files)
        {
            var document = NewDocument(jobId, batchId, file, now);
            _db.JobDocuments.Add(document);

            created.Add(new CreatedDocumentDto(
                document.Id, file.ClientRef, document.FileName, document.DocumentType, document.Status));
        }

        return created;
    }

    private static JobDocument NewDocument(Guid jobId, Guid batchId, CreateJobFileRequestDto file, DateTime now)
    {
        var id = Guid.NewGuid();
        var fileName = CleanFileName(file.FileName);

        return new JobDocument
        {
            Id = id,
            JobId = jobId,
            BatchId = batchId,
            FileName = fileName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? DefaultContentType : file.ContentType.Trim(),
            SizeBytes = file.SizeBytes,
            DocumentType = file.DocumentType!.Value,
            BlobName = $"{BlobFolder}/{jobId}/{id}/{fileName}",
            Status = DocumentStatus.Pending,
            CreatedAtUtc = now
        };
    }

    private void ValidateFiles(List<CreateJobFileRequestDto> files)
    {
        if (files.Count > _options.MaxFilesPerSubmit)
        {
            throw BusinessRuleException.BadRequest($"You can upload at most {_options.MaxFilesPerSubmit} files at a time.");
        }

        var refs = new HashSet<string>();

        foreach (var file in files)
        {
            if (!refs.Add(file.ClientRef))
            {
                throw BusinessRuleException.BadRequest("Duplicate file reference in request");
            }

            var name = CleanFileName(file.FileName);
            if (name.Length == 0)
            {
                throw BusinessRuleException.BadRequest("File name is empty");
            }

            var extensions = Path.GetExtension(name);
            if (!_allowedExtensions.Contains(extensions))
            {
                throw BusinessRuleException.BadRequest($"File type '{extensions}' is not allowed ({name}).");
            }

            if (file.SizeBytes > _options.MaxFileSizeBytes)
            {
                throw BusinessRuleException.BadRequest($"File '{name}' is larger than the allowed size.");
            }
        }
    }

    // Remove any folder path and control characters sent by the client.
    private static string CleanFileName(string name)
    {
        var normalized = name.Replace('\\', '/');
        var clean = Path.GetFileName(normalized).Trim();

        return new string(clean.Where(c => !char.IsControl(c)).ToArray());
    }

    private static BusinessRuleException JobNoExists(string jobno)
    {
        return BusinessRuleException.Conflict($"Job number {jobno} already exits");
    }
}
