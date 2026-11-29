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

        public JobsController(IJobService jobService)
        {
            _jobs = jobService;
        }

        [HttpGet("all-jobs")]
        public async Task<IActionResult> GetAll([FromQuery] JobQueryParameters query, CancellationToken ct)
        {
            var result = await _jobs.GetAllJobsAsync(query, ct);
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
    }
}
