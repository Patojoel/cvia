using System.Security.Cryptography;
using System.Text;

using CvIa.Application.Identity.Ports;

using Microsoft.AspNetCore.WebUtilities;

namespace CvIa.Infrastructure.Identity.Tokens;

/// <summary>32 octets aléatoires en base64url (43 caractères). Seul le SHA-256 du texte est gardé en base.</summary>
internal sealed class RandomRefreshTokenGenerator : IRefreshTokenGenerator
{
    public NewRefreshToken New()
    {
        var value = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return new NewRefreshToken(value, Hash(value));
    }

    public byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}