namespace CvIa.Api.Identity.Google;

/// <summary>
/// Le contenu du cookie <c>cvia_google</c> : tout ce qu'il faut au retour de Google, et rien d'autre. <paramref name="Intent"/> :
/// <c>null</c> pour une connexion, <c>link</c> (UC-013) ou <c>delete</c> (UC-010) pour un compte déjà connecté, dont l'id est
/// <paramref name="AccountId"/>. Les cookies de session sont <c>SameSite=Strict</c> et n'arrivent pas au retour de Google : le compte
/// est pris au départ, où ils arrivent, et gardé ici, chiffré et signé.
/// </summary>
internal sealed record GoogleSignInState(
    string State,
    string CodeVerifier,
    string CountryCode,
    string UiLanguage,
    string TermsVersion,
    string? ReferralCode,
    DateTimeOffset ExpiresAt,
    string? Intent = null,
    Guid? AccountId = null);