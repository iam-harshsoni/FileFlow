using Microsoft.EntityFrameworkCore;
using Uploads.Core.Contracts.Documents;
using Uploads.Core.Enums;
using Uploads.Core.Extensions;
using Uploads.Core.Interfaces;
using Uploads.Infrastructure.Persistence;

namespace Uploads.Infrastructure.Services;

public class DocumentManagementService : IDocumentManagementService
{
    private readonly UploadsDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IBlobStorage _blobs;

    public DocumentManagementService(UploadsDbContext db, ICurrentUser currentUser, IBlobStorage blobs)
    {
        _db = db;
        _currentUser = currentUser;
        _blobs = blobs;
    }

    public async Task<DocumentViewResponseDto> GetViewUrlAsync(Guid JobId, Guid DocumentId, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        var doc = await _db.JobDocuments
            .AsNoTracking()
            .Where(x => x.Id == DocumentId && x.JobId == JobId && x.Job.CreatedByUserId == userId)
            .FirstOrDefaultAsync(ct);

        if (doc is null)
        {
            throw BusinessRuleException.BadRequest("Document not found");
        }

        if (doc.Status != DocumentStatus.Clean)
        {
            throw BusinessRuleException.BadRequest("Only clean documents can be viewed");
        }

        var blob = await _blobs.GetBlobInfoAsync(BlobArea.Clean, doc.BlobName, ct);

        if (blob is null || blob.SizeBytes != doc.SizeBytes)
        {
            throw BusinessRuleException.BadRequest("Document file not found in storage.");
        }

        var sas = await _blobs.CreateDownloadSasAsync(BlobArea.Clean, doc.BlobName, TimeSpan.FromMinutes(5), ct);

        return new DocumentViewResponseDto(sas.Url.ToString(), sas.ExpiresAtUtc);

    }

    public async Task DeleteAsync(Guid JobId, Guid DocumentId, CancellationToken ct)
    {
        var userId = _currentUser.UserId;

        var doc = await _db.JobDocuments
            .Where(x =>
                x.Id == DocumentId &&
                x.JobId == JobId &&
                x.Job.CreatedByUserId == userId)
            .FirstOrDefaultAsync(ct);

        if (doc is null)
        {
            throw BusinessRuleException.NotFound("Document not found.");
        }

        // Prevent deletion while upload or scanning is in progress.
        if (doc.Status is not (
            DocumentStatus.Clean or
            DocumentStatus.Infected or
            DocumentStatus.Failed or
            DocumentStatus.Expired))
        {
            throw BusinessRuleException.BadRequest("Document cannot be deleted while it is being processed.");
        }

        // Delete from quarantine if the blob exists.
        var quarantineBlob = await _blobs.GetBlobInfoAsync(BlobArea.Quarantine, doc.BlobName, ct);

        if (quarantineBlob is not null)
        {
            await _blobs.DeleteAsync(BlobArea.Quarantine, doc.BlobName, ct);
        }

        // Delete from clean storage if the blob exists.
        var cleanBlob = await _blobs.GetBlobInfoAsync(BlobArea.Clean, doc.BlobName,ct);

        if (cleanBlob is not null)
        {
            await _blobs.DeleteAsync(BlobArea.Clean, doc.BlobName,ct);
        }

        // Delete database record only after storage deletion succeeds.
        _db.JobDocuments.Remove(doc);

        await _db.SaveChangesAsync(ct);
    }
}
