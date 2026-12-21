using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Shared.Csrf;

/// <summary>
/// Exige <c>X-CvIa-Request: 1</c> sur toute écriture sous <c>/api</c> : un autre site ne peut pas l'ajouter
/// sans preflight CORS, ce que la liste blanche des origines refuse.
/// </summary>
internal sealed class CsrfHeaderMiddleware(RequestDelegate next, IProblemDetailsService problemDetails)
{
    public const string HeaderName = "X-CvIa-Request";
    public const string Code = "CSRF_HEADER_MISSING";

    public async Task InvokeAsync(HttpContext context)
    {
        if (!MustCarryHeader(context.Request) || context.Request.Headers[HeaderName] == "1")
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Detail = "L'en-tête de protection est absent.",
        };
        problem.Extensions["code"] = Code;
        await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }

    private static bool MustCarryHeader(HttpRequest request) =>
        (HttpMethods.IsPost(request.Method) || HttpMethods.IsPut(request.Method)
            || HttpMethods.IsPatch(request.Method) || HttpMethods.IsDelete(request.Method))
        && request.Path.StartsWithSegments("/api")
        // Un fournisseur de paiement n'a ni cookie ni en-tête CSRF : sa signature fait foi (UC-023 R8).
        && !request.Path.StartsWithSegments("/api/v1/webhooks");
}