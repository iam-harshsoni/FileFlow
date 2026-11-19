using Uploads.Core.Enums;

namespace Uploads.Core.Contracts.Jobs
{
    public record CreateJobResponseDto(
        Guid JobId,
        string JobNo,
        Guid BatchId,
        List<CreatedDocumentDto> Documents);

    public record CreatedDocumentDto(
        Guid DocumentId,
        string ClientRef,
        string FileName,
        DocumentType DocumentType,
        DocumentStatus DocumentStatus);
}
