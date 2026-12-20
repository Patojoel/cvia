using CvIa.Domain.Shared.Errors;

using Microsoft.AspNetCore.Diagnostics;

namespace CvIa.Api.Shared.Middleware;

internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainError error || StatusCodeOf(error) is not { } status)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Detail = error.Message,
                Extensions = { ["code"] = error.Code },
            },
        });
    }

    private static int? StatusCodeOf(DomainError error) => error switch
    {
        NotFoundError => StatusCodes.Status404NotFound,
        ConflictError => StatusCodes.Status409Conflict,
        BusinessRuleViolation => StatusCodes.Status422UnprocessableEntity,
        _ => null,
    };
}