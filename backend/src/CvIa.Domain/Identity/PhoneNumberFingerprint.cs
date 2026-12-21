using System.Security.Cryptography;

namespace CvIa.Domain.Identity;

/// <summary>
/// Empreinte HMAC-SHA256 d'un numéro (32 octets) : retrouve les codes d'un numéro sans le stocker,
/// et dit à <c>Billing</c> « une fois par numéro ». Affichée muette.
/// </summary>
public sealed class PhoneNumberFingerprint : IEquatable<PhoneNumberFingerprint>
{
    public const int Length = 32;

    private readonly byte[] _bytes;

    private PhoneNumberFingerprint(byte[] bytes) => _bytes = bytes;

    public static PhoneNumberFingerprint FromBytes(ReadOnlySpan<byte> bytes) =>
        bytes.Length == Length
            ? new PhoneNumberFingerprint(bytes.ToArray())
            : throw new ArgumentException($"Une empreinte fait {Length} octets.", nameof(bytes));

    public byte[] ToBytes() => [.. _bytes];

    public bool Equals(PhoneNumberFingerprint? other) =>
        other is not null && CryptographicOperations.FixedTimeEquals(_bytes, other._bytes);

    public override bool Equals(object? obj) => Equals(obj as PhoneNumberFingerprint);

    public override int GetHashCode() => BitConverter.ToInt32(_bytes, 0);

    public override string ToString() => "[redacted]";
}