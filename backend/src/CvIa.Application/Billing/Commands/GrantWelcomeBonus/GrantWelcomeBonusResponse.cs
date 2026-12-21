namespace CvIa.Application.Billing.Commands.GrantWelcomeBonus;

/// <summary>Résultat de l'offre des crédits de bienvenue.</summary>
/// <param name="UserId">Le compte crédité, ou non.</param>
/// <param name="GrantedCredits">Le nombre de crédits offerts ; 0 si rien n'a été écrit.</param>
/// <param name="IsGranted"><c>false</c> si le numéro était déjà crédité (R1) ou si le pays n'offre rien (R3).</param>
public sealed record GrantWelcomeBonusResponse(Guid UserId, int GrantedCredits, bool IsGranted);