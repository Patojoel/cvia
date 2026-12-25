using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.AdjustCredits;

/// <summary>
/// UC-076 : corriger le solde d'un compte. Un rejeu de la clé par le même admin ne corrige pas deux fois (RC4). <see cref="SourceId"/> : le
/// paiement ou la tâche réparé (R9).
/// </summary>
public sealed record AdjustCreditsCommand(
    Guid AdminId, Guid AccountId, string IdempotencyKey, int Amount, CreditAdjustmentReason Reason, Guid? SourceId, string Comment)
    : ICommand<AdjustCreditsResponse>
{
    // Le commentaire est un texte libre : il ne sort dans aucun journal technique.
    public override string ToString() => nameof(AdjustCreditsCommand);
}