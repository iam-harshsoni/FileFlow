namespace Uploads.Core.Interfaces
{
    public interface IJobQueue
    {
        void EnqueueVerify(Guid documentId);
    }
}
