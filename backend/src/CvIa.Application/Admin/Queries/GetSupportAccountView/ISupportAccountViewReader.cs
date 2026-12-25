using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Admin.Queries.GetSupportAccountView;

/// <summary>Un paiement lu, avec sa fin : le statut se déduit dans le handler.</summary>
public sealed record SupportPaymentRow(
    Guid Id,
    DateTimeOffset RequestedAt,
    string PackName,
    int Credits,
    long AmountMinor,
    string Currency,
    string Method,
    string? ProviderRef,
    PaymentStepOutcome? Outcome);

public sealed record SupportAccountRows(
    SupportAccountReadModel Account,
    SupportBalanceReadModel Balance,
    IReadOnlyList<SupportMovementReadModel> Movements,
    IReadOnlyList<SupportPaymentRow> Payments,
    IReadOnlyList<SupportAiJobReadModel> AiJobs);

public interface ISupportAccountViewReader
{
    /// <summary>La fiche du compte, ou <c>null</c> s'il n'existe pas. <paramref name="now"/> écarte les crédits offerts échus.</summary>
    Task<SupportAccountRows?> Read(
        Guid accountId, string language, DateTimeOffset now, int maxMovements, int maxRecords, CancellationToken cancellationToken);
}