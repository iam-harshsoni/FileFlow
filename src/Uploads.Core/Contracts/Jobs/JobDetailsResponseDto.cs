namespace Uploads.Core.Contracts.Jobs;

public sealed record JobDetailsResponseDto(
    Guid JobId,
    string JobNo,
    string PartyName,
    List<JobDocumentResponseDto> Documents
);
