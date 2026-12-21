using CvIa.Application.Billing.Queries.GetMyPayment;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>Quatre tables : SQL pur paramétré, filtré par l'utilisateur du jeton dans chaque table (UC-023 R8).</summary>
internal sealed class SqlMyPaymentReader(CvIaDbContext db) : IMyPaymentReader
{
    public async Task<MyPaymentRow?> Find(Guid userId, Guid paymentId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT p.id AS id,
                   c.method AS method,
                   p.credits AS credits,
                   p.amount_minor AS amount_minor,
                   p.currency AS currency,
                   s.requested_at AS requested_at,
                   d.outcome AS outcome
            FROM payments p
            JOIN payment_states s ON s.payment_id = p.id AND s.user_id = {userId} AND s.step = 'paid'
            JOIN payment_collections c ON c.state_id = s.id AND c.user_id = {userId}
            LEFT JOIN payment_completed_steps d ON d.state_id = s.id AND d.user_id = {userId}
            WHERE p.id = {paymentId} AND p.user_id = {userId}
            """).ToListAsync(cancellationToken);

        return rows.Select(row => new MyPaymentRow(
                row.Id,
                row.Method,
                row.Credits,
                row.AmountMinor,
                row.Currency,
                row.RequestedAt,
                row.Outcome switch
                {
                    null => null,
                    PaymentCompletedStepRecordConfiguration.Confirmed => PaymentStepOutcome.Confirmed,
                    _ => PaymentStepOutcome.Rejected,
                }))
            .SingleOrDefault();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public string Method { get; set; } = "";
        public int Credits { get; set; }
        public long AmountMinor { get; set; }
        public string Currency { get; set; } = "";
        public DateTimeOffset RequestedAt { get; set; }
        public string? Outcome { get; set; }
    }
}