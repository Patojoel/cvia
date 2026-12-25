using CvIa.Application.Referrals.Queries.GetMyReferral;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Referrals.Readers;

/// <summary>UC-105 : toutes les lectures sont filtrées par le parrain, l'utilisateur du jeton. Aucun identifiant de filleul ne sort.</summary>
internal sealed class SqlMyReferralReader(CvIaDbContext db) : IMyReferralReader
{
    public Task<string?> FindCode(Guid userId, CancellationToken cancellationToken) =>
        db.ReferralCodes.AsNoTracking().Where(c => c.UserId == userId).Select(c => (string?)c.Code).SingleOrDefaultAsync(cancellationToken);

    public async Task<ReferralTotals> Totals(Guid userId, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<ReferralTotals>($"""
            SELECT count(*)::int AS referred_count, coalesce(sum(w.referrer_credits), 0)::int AS earned_credits
            FROM referrals r
            LEFT JOIN referral_rewards w ON w.user_id = r.user_id AND w.referrer_id = {userId}
            WHERE r.referrer_id = {userId}
            """).SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<ReferredReadModel>> Latest(Guid userId, int max, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<ReferredReadModel>($"""
            SELECT r.referred_at AS joined_at, w.rewarded_at AS rewarded_at, w.referrer_credits AS earned_credits
            FROM referrals r
            LEFT JOIN referral_rewards w ON w.user_id = r.user_id AND w.referrer_id = {userId}
            WHERE r.referrer_id = {userId}
            ORDER BY r.referred_at DESC, r.user_id
            LIMIT {max}
            """).ToListAsync(cancellationToken);
}