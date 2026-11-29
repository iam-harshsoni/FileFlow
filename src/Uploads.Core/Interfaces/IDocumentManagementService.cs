using Uploads.Core.Contracts.Documents;

namespace Uploads.Core.Interfaces
{
    public interface IDocumentManagementService
    {
        Task<DocumentViewResponseDto> GetViewUrlAsync(Guid JobId, Guid DocumentId, CancellationToken ct);

        Task DeleteAsync(Guid JobId, Guid DocumentId, CancellationToken ct);
    }
}
