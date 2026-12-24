namespace CvIa.Application.Identity.Queries.GetMe;

/// <summary>Le profil affiché par le front : jamais d'empreinte ni de date d'inscription.</summary>
/// <param name="Id">Identifiant du compte.</param>
/// <param name="CountryCode">Pays du compte (ex. CM).</param>
/// <param name="UiLanguage">Langue de l'interface : fr ou en.</param>
/// <param name="PhoneNumber">Numéro au format E.164, ou null.</param>
/// <param name="Email">E-mail (en minuscules), ou null.</param>
/// <param name="EmailVerified">Vrai si l'e-mail est vérifié ; faux s'il est seulement en attente de confirmation (ou absent).</param>
/// <param name="HasGoogleSignIn">Vrai si un compte Google est lié.</param>
/// <param name="IsAdmin">Vrai si le compte a le rôle admin : le front propose alors l'espace d'administration.</param>
public sealed record MeReadModel(Guid Id, string CountryCode, string UiLanguage, string? PhoneNumber, string? Email, bool EmailVerified, bool HasGoogleSignIn, bool IsAdmin);