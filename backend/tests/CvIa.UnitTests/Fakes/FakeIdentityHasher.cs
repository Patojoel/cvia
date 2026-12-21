using System.Security.Cryptography;
using System.Text;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

/// <summary>Déterministe, sans clé : mêmes propriétés que l'adapter réel (une empreinte par numéro, un haché par numéro et code).</summary>
internal sealed class FakeIdentityHasher : IIdentityHasher
{
    public PhoneNumberFingerprint Fingerprint(PhoneNumber phone) =>
        PhoneNumberFingerprint.FromBytes(SHA256.HashData(Encoding.UTF8.GetBytes("phone|" + phone.Value)));

    public byte[] HashCode(PhoneNumberFingerprint phoneFingerprint, string code) =>
        SHA256.HashData([.. phoneFingerprint.ToBytes(), .. Encoding.UTF8.GetBytes("|otp|" + code)]);

    public byte[] HashEmailToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes("email|" + token));
}