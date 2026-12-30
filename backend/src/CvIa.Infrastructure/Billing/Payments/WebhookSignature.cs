using System.Security.Cryptography;
using System.Text;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>La signature d'un webhook : HMAC-SHA256 du corps brut, en hexadécimal, comparé en temps constant.</summary>
internal static class WebhookSignature
{
    public static bool Matches(string secret, byte[] body, string signature)
    {
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        byte[] presented;
        try
        {
            presented = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expected, presented);
    }
}