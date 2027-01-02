using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Admin.Queries.GetSupportAccountView;

public sealed class GetSupportAccountViewHandler(ISupportAccountViewReader reader, TimeProvider clock)
    : IQueryHandler<GetSupportAccountViewQuery, SupportAccountViewReadModel>
{
    /// <summary>L'écran les montre page par page ; ces plafonds bornent seulement la réponse.</summary>
    public const int MaxMovements = 500;

    /// <summary>Paiements et tâches IA montrés.</summary>
    public const int MaxRecords = 200;

    public async Task<SupportAccountViewReadModel> Handle(GetSupportAccountViewQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var rows = await reader.Read(query.AccountId, query.Language, now, MaxMovements, MaxRecords, cancellationToken)
            ?? throw new AccountNotFound();
        return new SupportAccountViewReadModel(
            rows.Account,
            rows.Balance,
            rows.Movements,
            [.. rows.Payments.Select(p => new SupportPaymentReadModel(
                p.Id, p.RequestedAt, p.PackName, p.Credits, p.AmountMinor, p.Currency, p.Method, p.ProviderRef,
                PaymentStatuses.Code(PaymentStatuses.Deduce(p.Outcome, p.RequestedAt, now))))],
            rows.AiJobs);
    }
}