namespace Uploads.Core.Contracts.Jobs
{
    public record UpdateJobResponseDto(
       Guid JobId,
       string JobNo,
       Guid BatchId,
       List<CreatedDocumentDto> Documents);
}
