using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

/// <summary>
/// Déconnexion : <c>cvia_at</c> et <c>cvia_rt</c> sont effacés quelle que soit l'issue (UC-006). Posé au démarrage de la
/// réponse, car le gestionnaire d'exceptions vide les en-têtes avant d'écrire un ProblemDetails.
/// </summary>
internal sealed class ClearSessionCookiesAlwaysFilter(IOptions<IdentityCookiesOptions> options) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var response = context.HttpContext.Response;
        response.OnStarting(() =>
        {
            SessionCookies.Cleared(response, options);
            return Task.CompletedTask;
        });
        return next(context);
    }
}