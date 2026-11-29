using Uploads.Core.Contracts.Jobs;

namespace Uploads.Core.Interfaces
{
    public interface IJobService
    {
        Task<CreateJobResponseDto> CreateAsync(CreateJobRequestDto request, CancellationToken ct);
        Task<List<ListJobResponseDto>> GetAllJobsAsync(JobQueryParameters query, CancellationToken ct);
        Task<JobDetailsResponseDto> GetById(Guid jobId, CancellationToken ct);
        Task<UpdateJobResponseDto> UpdateAsync(Guid JobId, UpdateJobRequestDto request, CancellationToken ct);
        Task<DocumentViewResponseDto> GetDocumentViewUrlAsync(Guid jobId, Guid documentId, CancellationToken ct);
    }
}
