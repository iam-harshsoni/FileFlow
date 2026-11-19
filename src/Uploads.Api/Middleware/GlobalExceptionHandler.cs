using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Uploads.Core.Extensions;

namespace Uploads.Api.Middleware
{
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> _logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            ProblemDetails problem;

            if (exception is BusinessRuleException rule)
            {
                problem = new ProblemDetails { Status = rule.StatusCode, Title = rule.Message };
            }
            else
            {
                _logger.LogError(exception, "Unhandled Exception");
                problem = new ProblemDetails { Status = 500, Title = "Something went wrong" };
            }

            httpContext.Response.StatusCode = problem.Status!.Value;
            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);

            return true;
        }
    }
}
