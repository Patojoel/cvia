namespace CvIa.Domain.Identity;

/// <summary>
/// Ce que la demande de code a décidé, relu à la vérification (UC-003) : pays, canal, langue, version des conditions.
/// <paramref name="RequestedBy"/> : le compte qui a demandé un code d'ajout de numéro (UC-012), <c>null</c> pour un code de connexion.
/// </summary>
public sealed record OneTimeCodeContext(
    string CountryCode, OtpChannel Channel, UiLanguage Language, string TermsVersion, Guid? RequestedBy = null);