using Uploads.Core.Extensions;
using Xunit;

namespace Uploads.Tests.Support;

public static class Rule
{
    // Expects a BusinessRuleException with the given HTTP status code.
    public static async Task<BusinessRuleException> ThrowsAsync(int statusCode, Func<Task> action)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(action);
        Assert.Equal(statusCode, ex.StatusCode);
        return ex;
    }
}
