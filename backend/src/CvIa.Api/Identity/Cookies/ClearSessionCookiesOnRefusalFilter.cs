using CvIa.Domain.Shared.Errors;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

/// <summary>
/// Sur un refus 401 du renouvellement, efface <c>cvia_at</c> et <c>cvia_rt</c> (UC-005). Le gestionnaire d'exceptions
/// vide les en-têtes avant d'écrire le ProblemDetails : l'effacement est donc posé au démarrage de la réponse.
/// </summary>
internal sealed class ClearSessionCookiesOnRefusalFilter(IOptions<IdentityCookiesOptions> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (UnauthenticatedError)
        {
            var response = context.HttpContext.Response;
            response.OnStarting(() =>
            {
                SessionCookies.Cleared(response, options);
                return Task.CompletedTask;
            });
            throw;
        }
    }
}