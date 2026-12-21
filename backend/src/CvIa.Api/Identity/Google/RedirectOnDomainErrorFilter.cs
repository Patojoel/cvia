using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Google;

/// <summary>
/// Le visiteur arrive de Google par une navigation : il ne peut pas lire un ProblemDetails. Un refus connu du domaine devient
/// une redirection vers <c>{Frontend:BaseUrl}/auth?error=&lt;CODE&gt;</c>, sans aucune donnée personnelle dans l'adresse.
/// Une course d'unicité (deux connexions simultanées) devient <c>SIGN_IN_CONFLICT</c> ; une erreur inconnue suit son chemin habituel.
/// </summary>
internal sealed class RedirectOnDomainErrorFilter(IOptions<FrontendOptions> frontend) : IEndpointFilter
{
    private static readonly HashSet<string> KnownCodes =
    [
        "EMAIL_ALREADY_USED",
        "GOOGLE_EMAIL_NOT_VERIFIED",
        "GOOGLE_UNAVAILABLE",
        "TERMS_NOT_ACCEPTED",
        "COUNTRY_NOT_AVAILABLE",
    ];

    public const string Conflict = "SIGN_IN_CONFLICT";

    // Ici, EmailTaken ne vient que de l'index unique des e-mails vérifiés violé par une connexion simultanée (le contrôle du handler lève EmailAlreadyUsed).
    private static bool IsRace(DomainError error) => error is ConflictError or EmailTaken;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DomainError error) when (IsRace(error) || KnownCodes.Contains(error.Code))
        {
            return TypedResults.Redirect(frontend.Value.AuthErrorUrl(IsRace(error) ? Conflict : error.Code));
        }
    }
}