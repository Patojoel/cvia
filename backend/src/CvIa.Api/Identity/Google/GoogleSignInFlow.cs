using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using CvIa.Api.Identity.Cookies;
using CvIa.Api.Identity.Mappers;
using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.DeleteAccountWithGoogle;
using CvIa.Application.Identity.Commands.LinkGoogle;
using CvIa.Application.Identity.Commands.SignInWithGoogle;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Shared.Errors;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Google;

/// <summary>
/// Les deux navigations de la connexion Google. Le départ prépare l'état (<c>state</c> et secret PKCE) et envoie vers Google ;
/// le retour vérifie cet état, puis confie le code à la commande et pose les cookies de session.
/// Les refus du domaine deviennent des redirections vers le front (<see cref="RedirectOnDomainErrorFilter"/>).
/// </summary>
internal sealed partial class GoogleSignInFlow(
    IGoogleIdentityProvider google,
    GoogleSignInCookie stateCookie,
    IOptions<FrontendOptions> frontend,
    IOptions<IdentityCookiesOptions> sessionCookies,
    TimeProvider clock)
{
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string Cancelled = "GOOGLE_CANCELLED";
    public const string StateInvalid = "GOOGLE_STATE_INVALID";
    public const string Unavailable = "GOOGLE_UNAVAILABLE";

    public const string LinkIntent = "link";
    public const string DeleteIntent = "delete";
    public const string AccountDeleted = "ACCOUNT_DELETED";
    public const string SignInRequired = "SIGN_IN_REQUIRED";

    public IResult Start(GoogleStartRequest request, HttpContext context)
    {
        var state = Base64Url(RandomNumberGenerator.GetBytes(32));
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var expiresAt = clock.GetUtcNow() + GoogleSignInCookie.Lifetime;

        if (request.Intent is not null)
        {
            // UC-013, UC-010 : un compte déjà connecté ; le compte vient du jeton, jamais d'un paramètre.
            if (request.Intent is not (LinkIntent or DeleteIntent))
            {
                return Refused(InvalidRequest);
            }

            if (!Guid.TryParse(context.User.FindFirst("sub")?.Value, out var accountId))
            {
                return Refused(SignInRequired);
            }

            stateCookie.Write(context.Response, new GoogleSignInState(state, verifier, "", "", "", null, expiresAt, request.Intent, accountId));
            return TypedResults.Redirect(google.AuthorizationUrl(state, challenge).ToString());
        }

        if (!IsValid(request))
        {
            return Refused(InvalidRequest);
        }

        stateCookie.Write(context.Response, new GoogleSignInState(
            state, verifier, request.Country!, request.Language!, request.TermsVersion!, request.ReferralCode, expiresAt));

        return TypedResults.Redirect(google.AuthorizationUrl(state, challenge).ToString());
    }

    public async Task<IResult> Callback(
        GoogleCallbackRequest request, HttpRequest httpRequest, HttpResponse response, ICommandDispatcher commands, CancellationToken cancellationToken)
    {
        var saved = stateCookie.Read(httpRequest);
        stateCookie.Clear(response);

        if (request.Error is not null)
        {
            return Refused(request.Error == "access_denied" ? Cancelled : Unavailable);
        }

        if (saved is null || !StateMatches(saved.State, request.State) || string.IsNullOrEmpty(request.Code) || request.Code.Length > 2048)
        {
            return Refused(StateInvalid);
        }

        if (saved is { Intent: not null, AccountId: { } accountId })
        {
            return await CompleteForAccount(saved.Intent, accountId, request.Code, saved.CodeVerifier, response, commands, cancellationToken);
        }

        var result = await commands.Send(SignInWithGoogleMapper.ToCommand(request.Code, saved), cancellationToken);
        SessionCookies.SignedIn(response, result, sessionCookies, clock);
        return TypedResults.Redirect(frontend.Value.AppUrl);
    }

    /// <summary>
    /// UC-013 lier, UC-010 supprimer : un compte connecté revient de Google. Le résultat ou le refus revient au profil, par un code
    /// et sans donnée personnelle. Une suppression efface les cookies de session et renvoie à l'accueil de connexion.
    /// </summary>
    private async Task<IResult> CompleteForAccount(
        string intent, Guid accountId, string code, string verifier, HttpResponse response, ICommandDispatcher commands, CancellationToken cancellationToken)
    {
        try
        {
            if (intent == DeleteIntent)
            {
                await commands.Send(new DeleteAccountWithGoogleCommand(accountId, code, verifier), cancellationToken);
                SessionCookies.Cleared(response, sessionCookies);
                return TypedResults.Redirect(frontend.Value.AuthErrorUrl(AccountDeleted));
            }

            await commands.Send(new LinkGoogleCommand(accountId, code, verifier), cancellationToken);
            return TypedResults.Redirect(frontend.Value.ProfileUrl("google=linked"));
        }
        catch (DomainError refusal)
        {
            return TypedResults.Redirect(frontend.Value.ProfileUrl($"error={Uri.EscapeDataString(refusal.Code)}"));
        }
    }

    private RedirectHttpResult Refused(string code) => TypedResults.Redirect(frontend.Value.AuthErrorUrl(code));

    private static bool IsValid(GoogleStartRequest request) =>
        request.Country is not null && CountryPattern().IsMatch(request.Country)
        && request.Language is "fr" or "en"
        && request.TermsVersion is { Length: >= 1 and <= 32 }
        && (request.ReferralCode is null || ReferralPattern().IsMatch(request.ReferralCode));

    private static bool StateMatches(string expected, string? presented) =>
        presented is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(presented));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex CountryPattern();

    [GeneratedRegex("^[A-Za-z0-9]{1,32}$")]
    private static partial Regex ReferralPattern();
}