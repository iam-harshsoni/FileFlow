using Microsoft.AspNetCore.Mvc;
using Uploads.Core.Contracts.Documents;
using Uploads.Core.Interfaces;

namespace Uploads.Api.Controllers
{
    [Route("api/documents")]
    [ApiController]
    public class DocumentsController(IDocumentUploadService _uploads) : ControllerBase
    {
        // Used on app start to resume unfinished uploads.
        [HttpGet("pending")]
        public Task<List<PendingDocumentDto>> Pending(CancellationToken ct)
        {
            return _uploads.GetPendingAsync(ct);
        }

        // Safe to call many times. Every call gives a fresh SAS and the list of finished blocks.
        [HttpPost("{documentId:guid}/upload-session")]
        public Task<UploadSessionResponse> StartSession(Guid documentId, CancellationToken ct)
        {
            return _uploads.StartAsync(documentId, ct);
        }

        [HttpPost("{documentId:guid}/complete")]
        public Task<CompletedUploadResponse> CompleteSession(Guid documentId, CancellationToken ct)
        {
            return _uploads.CompleteAsync(documentId, ct);
        }

    }
}
