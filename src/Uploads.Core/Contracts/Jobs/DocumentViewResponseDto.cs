namespace Uploads.Core.Contracts.Jobs
{
    public sealed class DocumentViewResponseDto
    {
        public string Url { get; set; } = default!;
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
