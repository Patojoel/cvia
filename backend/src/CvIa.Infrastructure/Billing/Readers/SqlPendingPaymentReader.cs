using CvIa.Application.Billing.Queries.HasPendingPayment;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>Deux tables (intentions et fins) : SQL paramétré, <c>user_id</c> filtré dans chacune.</summary>
internal sealed class SqlPendingPaymentReader(CvIaDbContext db) : IPendingPaymentReader
{
    public async Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var pending = await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*)::int AS "Value"
            FROM payment_states s
            WHERE s.user_id = {userId} AND s.requested_at > {since}
              AND NOT EXISTS (SELECT 1 FROM payment_completed_steps d WHERE d.user_id = {userId} AND d.state_id = s.id)
            """).SingleAsync(cancellationToken);
        return pending > 0;
    }
}