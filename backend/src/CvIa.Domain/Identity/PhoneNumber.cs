using System.Text.RegularExpressions;

using CvIa.Domain.Identity.Errors;

namespace CvIa.Domain.Identity;

/// <summary>Numéro au format E.164 (« + », indicatif, numéro national). Affiché masqué, jamais en clair dans un log.</summary>
public readonly partial record struct PhoneNumber
{
    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public static PhoneNumber FromE164(string raw) =>
        E164().IsMatch(raw) ? new PhoneNumber(raw) : throw new PhoneNumberInvalid();

    public override string ToString() =>
        Value is null ? "[empty]" : $"{Value[..4]}{new string('•', Value.Length - 6)}{Value[^2..]}";

    [GeneratedRegex(@"^\+[1-9][0-9]{7,14}$")]
    private static partial Regex E164();
}