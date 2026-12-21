using CvIa.Domain.Identity.Errors;

namespace CvIa.Domain.Identity;

/// <summary>Donnée de référence paramétrée en base (PRD §6, §9). Lecture seule dans le module Identity.</summary>
public sealed class Country
{
    private readonly CountrySnapshot _data;

    private Country(CountrySnapshot data) => _data = data;

    public string Code => _data.Code;

    public static Country Restore(CountrySnapshot snapshot) => new(snapshot);

    /// <summary>R1 : un pays désactivé n'accepte ni demande de code ni inscription.</summary>
    public void EnsureAvailable()
    {
        if (!_data.IsActive)
        {
            throw new CountryNotAvailable();
        }
    }

    /// <summary>R2 : chiffres seuls, de la longueur du pays ; le numéro devient un E.164.</summary>
    public PhoneNumber ParsePhoneNumber(string nationalNumber)
    {
        var onlyDigits = nationalNumber.Length > 0 && nationalNumber.All(char.IsAsciiDigit);
        if (!onlyDigits || nationalNumber.Length != _data.NationalNumberLength)
        {
            throw new PhoneNumberInvalid();
        }

        return PhoneNumber.FromE164("+" + _data.DialCode + nationalNumber);
    }

    /// <summary>R9 : le canal doit être actif dans ce pays.</summary>
    public void EnsureChannel(OtpChannel channel)
    {
        if (!_data.OtpChannels.Contains(channel))
        {
            throw new OtpChannelUnavailable();
        }
    }
}