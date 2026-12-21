using CvIa.Domain.Identity.Errors;

namespace CvIa.Api.Identity.Cookies;

/// <summary>Sans cookie <c>cvia_rt</c> de la bonne forme, le renouvellement est refusé 401 avant toute commande : la base n'est pas touchée.</summary>
internal sealed class RequireRefreshCookieFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        SessionCookies.ReadRefreshToken(context.HttpContext.Request) is null ? throw new SessionInvalid() : next(context);
}