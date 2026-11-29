using Uploads.Core.Enums;

namespace Uploads.Core.Contracts.Jobs
{
    public record CreatedDocumentDto(
       Guid DocumentId,
       string ClientRef,
       string FileName,
       DocumentType DocumentType,
       DocumentStatus DocumentStatus);
}
