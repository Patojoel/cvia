namespace CvIa.Application.Identity.Queries.ListActiveCountries;

/// <summary>Un pays ouvert au service. Le nom s'affiche côté front à partir du code ISO.</summary>
/// <param name="Code">Code ISO 3166-1 alpha-2 (ex. CM).</param>
/// <param name="DialCode">Indicatif téléphonique avec le plus (ex. +237).</param>
/// <param name="NationalNumberLength">Nombre de chiffres du numéro national.</param>
/// <param name="OtpChannels">Canaux d'envoi du code actifs : sms, whatsapp.</param>
/// <param name="DefaultLanguage">Langue proposée par défaut : fr ou en.</param>
public sealed record CountryReadModel(
    string Code,
    string DialCode,
    int NationalNumberLength,
    IReadOnlyList<string> OtpChannels,
    string DefaultLanguage);