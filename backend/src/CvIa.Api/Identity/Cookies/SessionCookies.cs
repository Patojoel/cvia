using CvIa.Api.Identity.Responses;
using CvIa.Api.Shared.Authentication;
using CvIa.Application.Identity.Commands.SignInWithOtp;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

/// <summary>
/// Pose et efface les cookies de session. Exception validée à « un endpoint = une expression » : les jetons ne sortent
/// que par ici, en cookies HttpOnly, et jamais dans un corps JSON.
/// </summary>
internal static class SessionCookies
{
    public const string AccessPath = "/api";
    public const string RefreshPath = "/api/v1/auth/session";

    /// <summary>Pose <c>cvia_at</c> et <c>cvia_rt</c>, et renvoie le corps public, sans jeton.</summary>
    public static SignInWithOtpBody SignedIn(
        HttpResponse response, SignInWithOtpResponse result, IOptions<IdentityCookiesOptions> options, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        Append(response, SessionCookieNames.AccessToken, result.AccessToken, AccessPath, result.AccessTokenExpiresAt - now, options);
        Append(response, SessionCookieNames.RefreshToken, result.RefreshToken, RefreshPath, result.RefreshTokenExpiresAt - now, options);
        return new SignInWithOtpBody(result.UserId, result.UiLanguage, result.AccessTokenExpiresAt);
    }

    /// <summary>Efface les deux cookies (déconnexion, renouvellement refusé : UC-005, UC-006).</summary>
    public static void Cleared(HttpResponse response, IOptions<IdentityCookiesOptions> options)
    {
        Delete(response, SessionCookieNames.AccessToken, AccessPath, options);
        Delete(response, SessionCookieNames.RefreshToken, RefreshPath, options);
    }

    private static void Append(
        HttpResponse response, string name, string value, string path, TimeSpan maxAge, IOptions<IdentityCookiesOptions> options) =>
        response.Cookies.Append(name, value, Options(path, options, maxAge));

    private static void Delete(HttpResponse response, string name, string path, IOptions<IdentityCookiesOptions> options) =>
        response.Cookies.Delete(name, Options(path, options, maxAge: null));

    private static CookieOptions Options(string path, IOptions<IdentityCookiesOptions> options, TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        Secure = options.Value.Secure,
        SameSite = SameSiteMode.Strict,
        Path = path,
        MaxAge = maxAge,
        IsEssential = true,
    };
}