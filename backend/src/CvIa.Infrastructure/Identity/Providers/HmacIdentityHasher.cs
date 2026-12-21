using System.Security.Cryptography;
using System.Text;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>
/// HMAC-SHA256 à clé secrète. Les entrées sont préfixées (<c>phone|</c>, <c>otp|</c>, <c>email|</c>) pour qu'une empreinte de numéro
/// ne puisse jamais valoir un haché de code.
/// </summary>
internal sealed class HmacIdentityHasher(IOptions<IdentitySecretsOptions> options) : IIdentityHasher
{
    private readonly byte[] _key = options.Value.DecodeHashingKey()
        ?? throw new InvalidOperationException("Identity:Secrets:HashingKey doit être du base64 d'au moins 32 octets.");

    public PhoneNumberFingerprint Fingerprint(PhoneNumber phone) =>
        PhoneNumberFingerprint.FromBytes(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes("phone|" + phone.Value)));

    public byte[] HashCode(PhoneNumberFingerprint phoneFingerprint, string code)
    {
        byte[] input = [.. Encoding.UTF8.GetBytes("otp|"), .. phoneFingerprint.ToBytes(), .. Encoding.UTF8.GetBytes("|" + code)];
        return HMACSHA256.HashData(_key, input);
    }

    public byte[] HashEmailToken(string token) => HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes("email|" + token));
}