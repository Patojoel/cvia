using CvIa.Api.Identity.Responses;
using CvIa.Api.Shared.Authentication;
using CvIa.Application.Identity.Commands.RenewSession;
using CvIa.Application.Identity.Commands.SignInWithGoogle;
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
    private const int RefreshTokenLength = 43;

    /// <summary>Pose <c>cvia_at</c> et <c>cvia_rt</c>, et renvoie le corps public, sans jeton.</summary>
    public static SignInWithOtpBody SignedIn(
        HttpResponse response, SignInWithOtpResponse result, IOptions<IdentityCookiesOptions> options, TimeProvider clock)
    {
        SetTokens(response, result.AccessToken, result.AccessTokenExpiresAt, result.RefreshToken, result.RefreshTokenExpiresAt, options, clock);
        return new SignInWithOtpBody(result.UserId, result.UiLanguage, result.AccessTokenExpiresAt);
    }

    /// <summary>Pose <c>cvia_at</c> et <c>cvia_rt</c> après le retour de Google : la redirection ne porte aucun corps.</summary>
    public static void SignedIn(
        HttpResponse response, SignInWithGoogleResponse result, IOptions<IdentityCookiesOptions> options, TimeProvider clock) =>
        SetTokens(response, result.AccessToken, result.AccessTokenExpiresAt, result.RefreshToken, result.RefreshTokenExpiresAt, options, clock);

    /// <summary>Repose <c>cvia_at</c> et <c>cvia_rt</c> (nouvelle valeur) après un renouvellement, et renvoie le corps public.</summary>
    public static RenewSessionBody Renewed(
        HttpResponse response, RenewSessionResponse result, IOptions<IdentityCookiesOptions> options, TimeProvider clock)
    {
        SetTokens(response, result.AccessToken, result.AccessTokenExpiresAt, result.RefreshToken, result.RefreshTokenExpiresAt, options, clock);
        return new RenewSessionBody(result.AccessTokenExpiresAt);
    }

    /// <summary>
    /// Le jeton de renouvellement du cookie <c>cvia_rt</c>, ou <c>null</c> s'il manque ou n'a pas la forme d'un jeton
    /// (32 octets en base64url : 43 caractères). Il ne vient jamais du corps ni d'un en-tête.
    /// </summary>
    public static string? ReadRefreshToken(HttpRequest request) =>
        request.Cookies.TryGetValue(SessionCookieNames.RefreshToken, out var value) && value.Length == RefreshTokenLength ? value : null;

    /// <summary>Efface les deux cookies (déconnexion, renouvellement refusé : UC-005, UC-006).</summary>
    public static void Cleared(HttpResponse response, IOptions<IdentityCookiesOptions> options)
    {
        Delete(response, SessionCookieNames.AccessToken, AccessPath, options);
        Delete(response, SessionCookieNames.RefreshToken, RefreshPath, options);
    }

    private static void SetTokens(
        HttpResponse response,
        string accessToken,
        DateTimeOffset accessExpiresAt,
        string refreshToken,
        DateTimeOffset refreshExpiresAt,
        IOptions<IdentityCookiesOptions> options,
        TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        Append(response, SessionCookieNames.AccessToken, accessToken, AccessPath, accessExpiresAt - now, options);
        Append(response, SessionCookieNames.RefreshToken, refreshToken, RefreshPath, refreshExpiresAt - now, options);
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