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
        public async Task<List<PendingDocumentDto>> Pending(CancellationToken ct)
        {
            return await _uploads.GetPendingAsync(ct);
        }

        // Safe to call many times. Every call gives a fresh SAS and the list of finished blocks.
        [HttpPost("{documentId:guid}/upload-session")]
        public async Task<UploadSessionResponse> StartSession(Guid documentId, CancellationToken ct)
        {
            return await _uploads.StartAsync(documentId, ct);
        }

        [HttpPost("{documentId:guid}/complete")]
        public async Task<CompletedUploadResponse> CompleteSession(Guid documentId, CancellationToken ct)
        {
            return await _uploads.CompleteAsync(documentId, ct);
        }
    }
}
