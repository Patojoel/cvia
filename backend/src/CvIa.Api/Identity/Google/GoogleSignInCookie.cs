using System.Text.Json;

using CvIa.Api.Identity.Cookies;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Google;

/// <summary>
/// Le cookie HttpOnly <c>cvia_google</c> : l'état de la connexion en cours, chiffré et signé par Data Protection, valable 10 minutes.
/// <c>SameSite=Lax</c> : le retour de Google est une navigation venue d'un autre site, que <c>Strict</c> ne laisserait pas passer.
/// Un cookie absent, illisible, falsifié ou échu est traité comme absent.
/// </summary>
internal sealed class GoogleSignInCookie(IDataProtectionProvider protection, IOptions<IdentityCookiesOptions> cookies, TimeProvider clock)
{
    public const string Name = "cvia_google";
    public const string Path = "/api/v1/auth/google";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly IDataProtector _protector = protection.CreateProtector("cvia:google-sign-in:v1");

    public void Write(HttpResponse response, GoogleSignInState state) =>
        response.Cookies.Append(Name, _protector.Protect(JsonSerializer.Serialize(state)), Options(Lifetime));

    public void Clear(HttpResponse response) => response.Cookies.Delete(Name, Options(maxAge: null));

    public GoogleSignInState? Read(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(Name, out var value) || value.Length > 2048)
        {
            return null;
        }

        try
        {
            var state = JsonSerializer.Deserialize<GoogleSignInState>(_protector.Unprotect(value));
            return state is not null && state.ExpiresAt > clock.GetUtcNow() ? state : null;
        }
        catch (Exception error) when (error is System.Security.Cryptography.CryptographicException or JsonException or FormatException)
        {
            return null;
        }
    }

    private CookieOptions Options(TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        Secure = cookies.Value.Secure,
        SameSite = SameSiteMode.Lax,
        Path = Path,
        MaxAge = maxAge,
        IsEssential = true,
    };
}