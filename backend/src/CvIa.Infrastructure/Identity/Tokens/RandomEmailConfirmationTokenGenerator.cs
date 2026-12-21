using System.Security.Cryptography;

using CvIa.Application.Identity.Ports;

using Microsoft.AspNetCore.WebUtilities;

namespace CvIa.Infrastructure.Identity.Tokens;

/// <summary>32 octets aléatoires en base64url (43 caractères). Seule l'empreinte HMAC est gardée en base.</summary>
internal sealed class RandomEmailConfirmationTokenGenerator(IIdentityHasher hasher) : IEmailConfirmationTokenGenerator
{
    public NewEmailConfirmationToken New()
    {
        var value = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return new NewEmailConfirmationToken(value, hasher.HashEmailToken(value));
    }
}