using CvIa.Domain.Billing.Errors;

namespace CvIa.Domain.Billing.Payments;

/// <summary>Le numéro Mobile Money qui paie (UC-023 R5) : au format national du pays du compte, envoyé au fournisseur en E.164, jamais stocké.</summary>
public sealed record PayerPhoneNumber
{
    private PayerPhoneNumber(string e164) => E164 = e164;

    public string E164 { get; }

    /// <summary>Le numéro national (chiffres seuls, de la longueur du pays) précédé de l'indicatif, ou <see cref="PayerNumberInvalid"/>.</summary>
    public static PayerPhoneNumber FromNational(string nationalNumber, string dialCode, int nationalNumberLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dialCode);
        if (nationalNumber is null || nationalNumber.Length != nationalNumberLength || !nationalNumber.All(char.IsAsciiDigit))
        {
            throw new PayerNumberInvalid();
        }

        return new PayerPhoneNumber(dialCode + nationalNumber);
    }
}