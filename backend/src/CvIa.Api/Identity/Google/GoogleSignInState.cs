namespace CvIa.Api.Identity.Google;

/// <summary>Le contenu du cookie <c>cvia_google</c> : tout ce qu'il faut au retour de Google, et rien d'autre.</summary>
internal sealed record GoogleSignInState(
    string State,
    string CodeVerifier,
    string CountryCode,
    string UiLanguage,
    string TermsVersion,
    string? ReferralCode,
    DateTimeOffset ExpiresAt);