using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;

namespace CvIa.Api.Shared.Authentication;

/// <summary>UC-072 RC1 : à un compte sans rôle, l'espace admin répond comme une page qui n'existe pas (404, jamais 403).</summary>
internal sealed class AdminAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden
            && policy.Requirements.OfType<ClaimsAuthorizationRequirement>().Any(requirement => requirement.ClaimType == AdminAccess.ClaimType))
        {
            // UseStatusCodePages écrit le même ProblemDetails que pour une route inconnue.
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        return _default.HandleAsync(next, context, policy, authorizeResult);
    }
}