using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>Empreintes à clé secrète : ni le numéro ni le code ne sont écrits en base.</summary>
public interface IIdentityHasher
{
    PhoneNumberFingerprint Fingerprint(PhoneNumber phone);

    byte[] HashCode(PhoneNumberFingerprint phoneFingerprint, string code);
}