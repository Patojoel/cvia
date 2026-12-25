using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>Donnée de référence paramétrée en base (PRD §6, §9). Seule la langue par défaut se règle (UC-081).</summary>
public sealed class Country : Aggregate
{
    private readonly CountrySnapshot _data;

    private Country(CountrySnapshot data)
        : base(data.Version)
    {
        _data = data;
        DefaultLanguage = data.DefaultLanguage;
    }

    public string Code => _data.Code;

    public UiLanguage DefaultLanguage { get; private set; }

    public static Country Restore(CountrySnapshot snapshot) => new(snapshot);

    /// <summary>UC-081 : vaut pour les comptes créés ensuite ; la même langue ne change rien.</summary>
    public bool ChangeDefaultLanguage(UiLanguage language, int expectedVersion, Guid actorId, DateTimeOffset now)
    {
        if (language == DefaultLanguage)
        {
            return false;
        }

        ThrowIfStale(expectedVersion);
        var before = DefaultLanguage;
        DefaultLanguage = language;
        Record(new CountryDefaultLanguageChanged(Code, before, language, actorId, now));
        return true;
    }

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