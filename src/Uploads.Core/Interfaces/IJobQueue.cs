namespace Uploads.Core.Interfaces;

// Hangfire / Azure Serive Bus / Aws SNS/SQS
public interface IJobQueue
{
    void EnqueueVerify(Guid documentId);
    void EnqueueScan(Guid documentId);
    void EnqueueNotify(Guid documentId);
}
