using Uploads.Core.Enums;
using Xunit;

namespace Uploads.Tests.Core;

public class DocumentStatusesTests
{
    // If someone adds a new DocumentStatus, this test fails until the new status
    // is placed in one of the groups. That forces a decision.
    [Fact]
    public void EveryStatus_BelongsToExactlyOneGroup()
    {
        var groups = new[]
        {
            DocumentStatuses.Final,
            DocumentStatuses.Processing,
            DocumentStatuses.NotUploaded
        };

        foreach (var status in Enum.GetValues<DocumentStatus>())
        {
            Assert.Equal(1, groups.Count(g => g.Contains(status)));
        }
    }
}
