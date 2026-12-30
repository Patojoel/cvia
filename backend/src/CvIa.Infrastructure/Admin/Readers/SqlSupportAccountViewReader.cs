using CvIa.Application.Admin.Queries.GetSupportAccountView;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>
/// La fiche de support : une requête SQL par bloc, chacune filtrée par le compte regardé (les index commencent par <c>user_id</c>). Aucune
/// table de contenu (CV, lettres, offres, photos) n'est lue (UC-075 R2), ni le numéro, ni l'e-mail.
/// </summary>
internal sealed class SqlSupportAccountViewReader(CvIaDbContext db) : ISupportAccountViewReader
{
    public async Task<SupportAccountRows?> Read(
        Guid accountId, string language, DateTimeOffset now, int maxMovements, int maxRecords, CancellationToken cancellationToken)
    {
        var account = (await db.Database.SqlQuery<AccountRow>($"""
            SELECT r.terms_accepted_at AS registered_at,
                   u.country_code,
                   u.ui_language,
                   (u.phone_number IS NOT NULL) AS has_verified_phone,
                   (g.user_id IS NOT NULL) AS has_google,
                   (e.verified_at IS NOT NULL) AS has_verified_email,
                   d.requested_at AS deletion_requested_at,
                   (a.user_id IS NOT NULL) AS is_admin
            FROM users u
            LEFT JOIN user_registrations r ON r.user_id = u.id
            LEFT JOIN user_google_identities g ON g.user_id = u.id
            LEFT JOIN user_emails e ON e.user_id = u.id
            LEFT JOIN user_deletions d ON d.user_id = u.id
            LEFT JOIN user_admin_roles a ON a.user_id = u.id
            WHERE u.id = {accountId}
            """).ToListAsync(cancellationToken)).SingleOrDefault();
        if (account is null)
        {
            return null;
        }

        return new SupportAccountRows(
            new SupportAccountReadModel(
                account.RegisteredAt, account.CountryCode, account.UiLanguage, account.HasVerifiedPhone, account.HasGoogle,
                account.HasVerifiedEmail, account.DeletionRequestedAt, account.IsAdmin),
            await Balance(accountId, now, cancellationToken),
            await Movements(accountId, maxMovements, cancellationToken),
            await Payments(accountId, language, maxRecords, cancellationToken),
            await AiJobs(accountId, maxRecords, cancellationToken));
    }

    // Les crédits offerts partent dans l'ordre des échéances : le prochain lot à échoir est le premier dont il reste quelque chose.
    private async Task<SupportBalanceReadModel> Balance(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var row = (await db.Database.SqlQuery<BalanceRow>($"""
            WITH lots AS (
                SELECT l.expires_at,
                       COALESCE(sum(l.amount) OVER (ORDER BY l.expires_at, l.id ROWS BETWEEN 1 FOLLOWING AND UNBOUNDED FOLLOWING), 0) AS later
                FROM credit_entries l
                WHERE l.user_id = {accountId}
                  AND l.expires_at IS NOT NULL
                  AND l.amount > 0
                  AND NOT EXISTS (
                      SELECT 1 FROM credit_entries x WHERE x.user_id = {accountId} AND x.kind = 'expiry' AND x.source_id = l.id))
            SELECT b.available,
                   b.offered,
                   (SELECT min(l.expires_at) FROM lots l WHERE l.expires_at > {now} AND b.offered > l.later) AS next_offered_expiry
            FROM credit_balances b
            WHERE b.user_id = {accountId}
            """).ToListAsync(cancellationToken)).SingleOrDefault();
        return row is null ? new SupportBalanceReadModel(0, 0, null) : new SupportBalanceReadModel(row.Available, row.Offered, row.NextOfferedExpiry);
    }

    private async Task<IReadOnlyList<SupportMovementReadModel>> Movements(Guid accountId, int count, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<MovementRow>($"""
            SELECT e.kind, e.amount, e.created_at, e.expires_at, a.reason AS adjustment_reason
            FROM credit_entries e
            LEFT JOIN credit_adjustments a ON a.entry_id = e.id AND a.user_id = {accountId}
            WHERE e.user_id = {accountId}
            ORDER BY e.created_at DESC, e.id DESC
            LIMIT {count}
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new SupportMovementReadModel(row.Kind, row.Amount, row.CreatedAt, row.ExpiresAt, row.AdjustmentReason))];
    }

    private async Task<IReadOnlyList<SupportPaymentRow>> Payments(Guid accountId, string language, int count, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<PaymentRow>($"""
            SELECT p.id,
                   s.requested_at,
                   k.name AS pack_name,
                   p.credits,
                   p.amount_minor,
                   p.currency,
                   c.method,
                   l.provider_ref,
                   f.outcome
            FROM payments p
            JOIN payment_states s ON s.payment_id = p.id AND s.user_id = {accountId}
            JOIN payment_collections c ON c.state_id = s.id AND c.user_id = {accountId}
            JOIN credit_pack_names k ON k.pack_id = p.pack_id AND k.language = {language}
            LEFT JOIN payment_launches l ON l.state_id = s.id AND l.user_id = {accountId}
            LEFT JOIN payment_completed_steps f ON f.state_id = s.id AND f.user_id = {accountId}
            WHERE p.user_id = {accountId}
            ORDER BY s.requested_at DESC, p.id DESC
            LIMIT {count}
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new SupportPaymentRow(
            row.Id, row.RequestedAt, row.PackName, row.Credits, row.AmountMinor, row.Currency, row.Method, row.ProviderRef,
            row.Outcome switch
            {
                null => null,
                "confirmed" => PaymentStepOutcome.Confirmed,
                _ => PaymentStepOutcome.Rejected,
            }))];
    }

    private async Task<IReadOnlyList<SupportAiJobReadModel>> AiJobs(Guid accountId, int count, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<AiJobRow>($"""
            SELECT j.id,
                   j.requested_at,
                   j.kind,
                   s.outcome,
                   s.error_code,
                   (r.credits - CASE WHEN f.outcome = {BillingCodes.Debited}
                        THEN (SELECT COALESCE(sum(e.amount), 0) FROM credit_entries e
                              WHERE e.user_id = {accountId} AND e.kind = {BillingCodes.Refund} AND e.source_id = r.id)
                        ELSE 0 END)::int AS reserved_credits,
                   f.outcome AS reservation_outcome
            FROM ai_jobs j
            LEFT JOIN ai_job_completed_steps s ON s.job_id = j.id AND s.user_id = {accountId}
            LEFT JOIN credit_reservations r ON r.id = j.reservation_id AND r.user_id = {accountId}
            LEFT JOIN credit_reservation_completed_steps f ON f.reservation_id = r.id AND f.user_id = {accountId}
            WHERE j.user_id = {accountId}
            ORDER BY j.requested_at DESC, j.id DESC
            LIMIT {count}
            """).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new SupportAiJobReadModel(
            row.Id, row.RequestedAt, row.Kind, row.Outcome ?? "pending", row.ErrorCode, row.ReservedCredits, row.ReservationOutcome))];
    }

    private sealed class AccountRow
    {
        public DateTimeOffset? RegisteredAt { get; set; }
        public string CountryCode { get; set; } = "";
        public string UiLanguage { get; set; } = "";
        public bool HasVerifiedPhone { get; set; }
        public bool HasGoogle { get; set; }
        public bool HasVerifiedEmail { get; set; }
        public DateTimeOffset? DeletionRequestedAt { get; set; }
        public bool IsAdmin { get; set; }
    }

    private sealed class BalanceRow
    {
        public int Available { get; set; }
        public int Offered { get; set; }
        public DateTimeOffset? NextOfferedExpiry { get; set; }
    }

    private sealed class MovementRow
    {
        public string Kind { get; set; } = "";
        public int Amount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
        public string? AdjustmentReason { get; set; }
    }

    private sealed class PaymentRow
    {
        public Guid Id { get; set; }
        public DateTimeOffset RequestedAt { get; set; }
        public string PackName { get; set; } = "";
        public int Credits { get; set; }
        public long AmountMinor { get; set; }
        public string Currency { get; set; } = "";
        public string Method { get; set; } = "";
        public string? ProviderRef { get; set; }
        public string? Outcome { get; set; }
    }

    private sealed class AiJobRow
    {
        public Guid Id { get; set; }
        public DateTimeOffset RequestedAt { get; set; }
        public string Kind { get; set; } = "";
        public string? Outcome { get; set; }
        public string? ErrorCode { get; set; }
        public int? ReservedCredits { get; set; }
        public string? ReservationOutcome { get; set; }
    }
}