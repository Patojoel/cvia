namespace CvIa.Domain.Identity;

/// <summary>Ce que la demande de code a décidé, relu à la vérification (UC-003) : pays, canal, langue, version des conditions.</summary>
public sealed record OneTimeCodeContext(string CountryCode, OtpChannel Channel, UiLanguage Language, string TermsVersion);