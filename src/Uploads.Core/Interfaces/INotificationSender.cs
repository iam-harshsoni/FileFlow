namespace Uploads.Core.Interfaces;

public record FileProblem(string FileName, string Reason);

public record BatchSummary(
    Guid BatchId,
    Guid JobId,
    string JobNo,
    string UserId,
    int TotalFiles,
    int SucceededFiles,
    IReadOnlyList<FileProblem> InfectedFiles,
    IReadOnlyList<FileProblem> FailedFiles);

public interface INotificationSender
{
    Task SendBatchSummaryAsync(BatchSummary summary, CancellationToken ct);
}
