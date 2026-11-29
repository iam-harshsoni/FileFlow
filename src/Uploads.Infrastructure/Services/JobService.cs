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

namespace Uploads.Infrastructure.Services
{
    public class JobService : IJobService
    {
        private readonly UploadsDbContext _db;
        private readonly ICurrentUser _currentUser;
        private readonly TimeProvider _time;
        private readonly UploadOptions _options;
        private readonly HashSet<string> _allowedExtensions;

        public JobService(UploadsDbContext db, ICurrentUser currentUser, TimeProvider time, IOptions<UploadOptions> options)
        {
            _db = db;
            _currentUser = currentUser;
            _time = time;
            _options = options.Value;
            _allowedExtensions = new HashSet<string>(_options.AllowedExtensions, StringComparer.OrdinalIgnoreCase);
        }

        public async Task<List<ListJobResponseDto>> GetAllJobsAsync(JobQueryParameters query, CancellationToken ct)
        {
            var q = _db.Jobs.AsNoTracking().AsQueryable();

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

        public async Task<CreateJobResponseDto> CreateAsync(CreateJobRequestDto request, CancellationToken ct)
        {
            var jobNo = request.JobNo.Trim();
            var partyName = request.PartyName.Trim();

            ValidateFiles(request.Files);

            if (await _db.Jobs.AnyAsync(x => x.JobNo == jobNo, ct))
            {
                throw JobNoExists(jobNo);
            }

            var now = _time.GetUtcNow().UtcDateTime;
            var jobId = Guid.NewGuid();
            var batchId = Guid.NewGuid();

            var job = new Job
            {
                Id = jobId,
                JobNo = jobNo,
                PartyName = partyName,
                CreatedAtUtc = now,
                CreatedByUserId = _currentUser.UserId
            };

            var created = new List<CreatedDocumentDto>();

            foreach (var file in request.Files)
            {
                var documentId = Guid.NewGuid();
                var fileName
                               = CleanFileName(file.FileName);
                var blobPrefix = nameof(JobService).Replace("Service", "");

                job.Documents.Add(new JobDocument
                {
                    Id = documentId,
                    BatchId = batchId,
                    FileName = fileName,
                    ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                        ? "application/octet-stream"
                        : file.ContentType.Trim(),
                    SizeBytes = file.SizeBytes,
                    DocumentType = file.DocumentType!.Value,
                    BlobName = $"{blobPrefix}/{jobId}/{documentId}/{fileName}",
                    Status = DocumentStatus.Pending,
                    CreatedAtUtc = now
                });

                created.Add(new CreatedDocumentDto(documentId, file.ClientRef, fileName, file.DocumentType!.Value, DocumentStatus.Pending));
            }
            _db.Jobs.Add(job);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Two users saved the same JobNo at the same time.
                throw JobNoExists(jobNo);
            }

            return new CreateJobResponseDto(jobId, jobNo, batchId, created);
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
                if (!refs.Add(file.FileName))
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
}
