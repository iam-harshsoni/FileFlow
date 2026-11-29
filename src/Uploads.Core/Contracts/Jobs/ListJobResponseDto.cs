namespace Uploads.Core.Contracts.Jobs
{
    public sealed record ListJobResponseDto(
        Guid Id,
        string JobNo,
        string PartyName,
        int TotalDocuments);

    public sealed record JobQueryParameters(string? Search);
}
