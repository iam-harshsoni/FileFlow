using Uploads.Core.Contracts.Jobs;

namespace Uploads.Core.Interfaces
{
    public interface IJobService
    {
        Task<CreateJobResponseDto> CreateAsync(CreateJobRequestDto request, CancellationToken ct);
    }
}
