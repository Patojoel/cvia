using System.Security.Cryptography;
using System.Text;

using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

/// <summary>
/// Le cookie HttpOnly <c>cvia_device</c> : l'appareil qui demande des codes (UC-002 R7). Sa valeur est <c>{id}.{signature}</c> :
/// l'HMAC-SHA256 de l'id, avec une clé dérivée (HKDF) de la clé des empreintes sous un libellé propre au cookie.
/// Sans cela, n'importe qui pourrait choisir un nouvel id à chaque demande et contourner le plafond par appareil.
/// Un cookie absent, mal formé ou mal signé est traité comme absent : l'appelant en fabrique un nouveau.
/// </summary>
internal sealed class DeviceCookie(IOptions<IdentitySecretsOptions> secrets, IOptions<IdentityCookiesOptions> cookies)
{
    public const string Name = "cvia_device";

    /// <summary>Toute l'API : les codes se demandent sous <c>/auth</c> et sous <c>/me</c> (ajout d'un numéro, suppression du compte).</summary>
    public const string CookiePath = "/api/v1";

    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(400);

    private readonly byte[] _key = HKDF.DeriveKey(
        HashAlgorithmName.SHA256,
        secrets.Value.DecodeHashingKey() ?? throw new InvalidOperationException("Identity:Secrets:HashingKey invalide."),
        outputLength: 32,
        salt: null,
        info: Encoding.UTF8.GetBytes("cvia:device-cookie:v1"));

    /// <summary>L'appareil du cookie, ou <c>null</c> s'il manque, est mal formé ou n'est pas signé par nous.</summary>
    public Guid? Read(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(Name, out var value) || value.Length != 101)
        {
            return null;
        }

        var parts = value.Split('.');
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var id) || id == Guid.Empty || parts[1].Length != 64)
        {
            return null;
        }

        byte[] presented;
        try
        {
            presented = Convert.FromHexString(parts[1]);
        }
        catch (FormatException)
        {
            return null;
        }

        return CryptographicOperations.FixedTimeEquals(presented, Sign(id)) ? id : null;
    }

    public void Write(HttpResponse response, Guid deviceId) =>
        response.Cookies.Append(Name, $"{deviceId}.{Convert.ToHexStringLower(Sign(deviceId))}", new CookieOptions
        {
            HttpOnly = true,
            Secure = cookies.Value.Secure,
            SameSite = SameSiteMode.Strict,
            Path = CookiePath,
            MaxAge = Lifetime,
            IsEssential = true,
        });

    private byte[] Sign(Guid id) => HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(id.ToString()));
}