using Microsoft.Extensions.Logging;
using Uploads.Core.Interfaces;

namespace Uploads.Infrastructure.Jobs
{
    public class NoOpJobQueue(ILogger<NoOpJobQueue> logger) : IJobQueue
    {
        public void EnqueueVerify(Guid documentId)
        {
            logger.LogInformation("Hangfire is not wired yet. Document {documentId} was not queued.", documentId);
        }
    }
}
