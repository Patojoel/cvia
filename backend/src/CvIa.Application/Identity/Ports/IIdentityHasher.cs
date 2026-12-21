using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>Empreintes à clé secrète : ni le numéro ni le code ne sont écrits en base.</summary>
public interface IIdentityHasher
{
    PhoneNumberFingerprint Fingerprint(PhoneNumber phone);

    byte[] HashCode(PhoneNumberFingerprint phoneFingerprint, string code);

    /// <summary>L'empreinte HMAC du jeton d'un lien de confirmation d'e-mail (UC-009).</summary>
    byte[] HashEmailToken(string token);
}