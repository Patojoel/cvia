using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using CvIa.Api.Identity.Cookies;
using CvIa.Api.Identity.Mappers;
using CvIa.Api.Identity.Requests;
using CvIa.Application.Identity.Commands.SignInWithGoogle;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;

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

    public IResult Start(GoogleStartRequest request, HttpResponse response)
    {
        if (!IsValid(request))
        {
            return Refused(InvalidRequest);
        }

        var state = Base64Url(RandomNumberGenerator.GetBytes(32));
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        stateCookie.Write(response, new GoogleSignInState(
            state, verifier, request.Country!, request.Language!, request.TermsVersion!, request.ReferralCode, clock.GetUtcNow() + GoogleSignInCookie.Lifetime));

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

        var result = await commands.Send(SignInWithGoogleMapper.ToCommand(request.Code, saved), cancellationToken);
        SessionCookies.SignedIn(response, result, sessionCookies, clock);
        return TypedResults.Redirect(frontend.Value.AppUrl);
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