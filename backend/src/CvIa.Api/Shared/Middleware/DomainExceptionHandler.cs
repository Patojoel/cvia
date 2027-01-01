using System.Globalization;

using CvIa.Domain.Shared.Errors;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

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
        if (error is TooManyRequestsError limit)
        {
            httpContext.Response.Headers.RetryAfter = limit.RetryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        }

        var problem = new ProblemDetails { Status = status, Detail = error.Message };
        problem.Extensions["code"] = error.Code;
        foreach (var (name, value) in error.Details)
        {
            problem.Extensions[name] = value;
        }

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
        });
    }

    private static int? StatusCodeOf(DomainError error) => error switch
    {
        UnauthenticatedError => StatusCodes.Status401Unauthorized,
        NotFoundError => StatusCodes.Status404NotFound,
        ConflictError => StatusCodes.Status409Conflict,
        BusinessRuleViolation => StatusCodes.Status422UnprocessableEntity,
        PayloadTooLargeError => StatusCodes.Status413PayloadTooLarge,
        TooManyRequestsError => StatusCodes.Status429TooManyRequests,
        ServiceUnavailableError => StatusCodes.Status503ServiceUnavailable,
        _ => null,
    };
}