namespace CvIa.Api.Identity.Requests;

/// <summary>
/// Départ de la connexion Google : une navigation du navigateur, pas un appel <c>fetch</c>. Aucune annotation de validation :
/// un paramètre invalide ne renvoie pas un 400 mais une redirection vers le front avec <c>error=INVALID_REQUEST</c>.
/// </summary>
/// <param name="Country">Pays du compte à créer (ISO 3166-1 alpha-2, ex. CM).</param>
/// <param name="Language">Langue de l'interface du compte à créer : fr ou en.</param>
/// <param name="TermsVersion">Version des conditions que le visiteur a acceptées.</param>
/// <param name="ReferralCode">Code de parrainage facultatif (lettres et chiffres, 32 au plus).</param>
/// <param name="Intent">
/// Absent pour se connecter. <c>link</c> : lier Google au compte connecté (UC-013) ; <c>delete</c> : confirmer la suppression du compte
/// connecté (UC-010). Ces deux-là exigent d'être connecté et ignorent les autres paramètres.
/// </param>
public sealed record GoogleStartRequest(string? Country, string? Language, string? TermsVersion, string? ReferralCode, string? Intent = null);