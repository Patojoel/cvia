using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.PurchaseCredits;

/// <summary>UC-023 : les crédits d'un paiement confirmé, sans échéance (R12), rattachés au paiement (un seul achat par paiement en base, R10).</summary>
public sealed class PurchaseCreditsHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<PurchaseCreditsCommand, PurchaseCreditsResponse>
{
    public async Task<PurchaseCreditsResponse> Handle(PurchaseCreditsCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.Find(command.UserId, cancellationToken) ?? CreditAccount.Open(command.UserId);
        account.Purchase(ids.NewId(), command.Credits, command.PaymentId, clock.GetUtcNow());
        await accounts.Save(account, cancellationToken);
        return new PurchaseCreditsResponse(command.UserId, command.Credits);
    }
}