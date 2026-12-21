using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.SignInWithGoogle;

/// <summary>Retour de Google : connecte le visiteur, et crée son compte la première fois (sans numéro).</summary>
/// <param name="AuthorizationCode">Le code reçu de Google.</param>
/// <param name="CodeVerifier">Le secret PKCE gardé dans le cookie <c>cvia_google</c>.</param>
/// <param name="CountryCode">Pays choisi au départ, utilisé à la création seulement.</param>
/// <param name="UiLanguage">Langue choisie au départ, utilisée à la création seulement.</param>
/// <param name="TermsVersion">Version des conditions acceptée au départ.</param>
/// <param name="ReferralCode">Code de parrainage, retenu à la création seulement.</param>
public sealed record SignInWithGoogleCommand(
    string AuthorizationCode,
    string CodeVerifier,
    string CountryCode,
    string UiLanguage,
    string TermsVersion,
    string? ReferralCode) : ICommand<SignInWithGoogleResponse>
{
    public override string ToString() => nameof(SignInWithGoogleCommand);
}