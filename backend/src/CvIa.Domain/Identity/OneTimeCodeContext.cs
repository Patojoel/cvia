namespace CvIa.Domain.Identity;

/// <summary>Ce à quoi sert un code : il ne sert qu'à cela (UC-012 R6, UC-010).</summary>
public enum OneTimeCodePurpose
{
    SignIn,
    AddPhoneNumber,
    DeleteAccount,
}

/// <summary>
/// Ce que la demande de code a décidé, relu à la vérification (UC-003) : pays, canal, langue, version des conditions.
/// <paramref name="RequestedBy"/> : le compte qui a demandé un code d'ajout de numéro (UC-012) ou de suppression (UC-010), <c>null</c>
/// pour un code de connexion. <paramref name="Purpose"/> : ce à quoi le code sert.
/// </summary>
public sealed record OneTimeCodeContext(
    string CountryCode,
    OtpChannel Channel,
    UiLanguage Language,
    string TermsVersion,
    Guid? RequestedBy = null,
    OneTimeCodePurpose Purpose = OneTimeCodePurpose.SignIn);