using Uploads.Core.Contracts.Documents;

namespace Uploads.Core.Interfaces
{
    public interface IDocumentUploadService
    {
        Task<UploadSessionResponse> StartAsync(Guid documentId, CancellationToken ct);
        Task<CompletedUploadResponse> CompleteAsync(Guid documentId, CancellationToken ct);
        Task<List<PendingDocumentDto>> GetPendingAsync(CancellationToken ct);
    }
}
