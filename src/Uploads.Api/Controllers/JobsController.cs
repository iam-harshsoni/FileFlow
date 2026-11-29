using Microsoft.AspNetCore.Mvc;
using Uploads.Core.Contracts.Jobs;
using Uploads.Core.Interfaces;

namespace Uploads.Api.Controllers
{
    [Route("api/jobs")]
    [ApiController]

    public class JobsController : ControllerBase
    {
        private readonly IJobService _jobs;
        private readonly IDocumentManagementService _documentManagement;

        public JobsController(IJobService jobService, IDocumentManagementService documentManagement)
        {
            _jobs = jobService;
            _documentManagement = documentManagement;
        }

        [HttpGet("all-jobs")]
        public async Task<IActionResult> GetAll([FromQuery] JobQueryParameters query, CancellationToken ct)
        {
            var result = await _jobs.GetAllJobsAsync(query, ct);
            return Ok(result);
        }


        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(JobDetailsResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<JobDetailsResponseDto>> GetById(Guid id, CancellationToken ct)
        {
            var result = await _jobs.GetById(id, ct);
            return Ok(result);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UpdateJobResponseDto>> Update(Guid id, [FromBody] UpdateJobRequestDto request, CancellationToken ct)
        {
            var result = await _jobs.UpdateAsync(id, request, ct);
            return Ok(result);
        }

        [HttpGet("{jobId:guid}/documents/{documentId:guid}/view")]
        [ProducesResponseType(typeof(DocumentViewResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<DocumentViewResponseDto>> GetDocumentViewUrl(Guid jobId, Guid documentId, CancellationToken ct)
        {
            var result = await _jobs.GetDocumentViewUrlAsync(jobId, documentId, ct);
            return Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(typeof(CreateJobResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CreateJobResponseDto>> Create(CreateJobRequestDto request, CancellationToken ct)
        {
            var result = await _jobs.CreateAsync(request, ct);
            return Created($"/api/jobs/{result.JobId}", result);
        }

        [HttpDelete("{jobId:guid}/documents/{documentId:guid}")]
        public async Task<IActionResult> DeleteDocument(Guid jobId, Guid documentId, CancellationToken ct)
        {
            await _documentManagement.DeleteAsync(jobId, documentId, ct);
            return NoContent();
        }
    }
}
