using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.PurchaseCredits;

/// <summary>
/// UC-023 : les crédits d'un paiement confirmé, sans échéance (R12), rattachés au paiement (un seul achat par paiement en base, R10). Ce que le
/// support a déjà ajouté pour ce paiement resté sans réponse est retiré (UC-076 R9) : une confirmation tardive ne crédite pas deux fois.
/// Demandé deux fois (l'événement, puis la relance) : le second ne fait rien.
/// </summary>
public sealed class PurchaseCreditsHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<PurchaseCreditsCommand, PurchaseCreditsResponse>
{
    public async Task<PurchaseCreditsResponse> Handle(PurchaseCreditsCommand command, CancellationToken cancellationToken)
    {
        // Le compte se lit avant la correction : une correction faite entre les deux change la version, et l'écriture est refusée puis rejouée.
        var account = await accounts.Find(command.UserId, cancellationToken) ?? CreditAccount.Open(command.UserId);
        if (await accounts.CreditsFrom(command.UserId, CreditEntryKind.Purchase, command.PaymentId, cancellationToken) > 0)
        {
            return new PurchaseCreditsResponse(command.UserId, Credits: 0);
        }

        var corrected = await accounts.CreditsFrom(command.UserId, CreditEntryKind.Adjustment, command.PaymentId, cancellationToken);
        var credits = command.Credits - corrected;
        if (credits > 0)
        {
            account.Purchase(ids.NewId(), credits, command.PaymentId, clock.GetUtcNow());
            await accounts.Save(account, cancellationToken);
        }

        return new PurchaseCreditsResponse(command.UserId, Math.Max(0, credits));
    }
}