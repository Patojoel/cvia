using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Persistence;

/// <summary>Une seule instruction par lot, dans la transaction de la commande.</summary>
internal sealed class EfObtainedPostingRepository(CvIaDbContext db) : IObtainedPostingRepository
{
    public async Task<int> AddMissing(IReadOnlyList<ObtainedPosting> postings, CancellationToken cancellationToken)
    {
        Guid[] users = [.. postings.Select(p => p.UserId)];
        string[] prints = [.. postings.Select(p => p.Fingerprint)];
        DateTimeOffset[] dates = [.. postings.Select(p => p.ObtainedAt)];
        return await db.Database.ExecuteSqlAsync($"""
            INSERT INTO obtained_postings (user_id, fingerprint, obtained_at)
            SELECT o.user_id, o.fingerprint, o.obtained_at FROM unnest({users}, {prints}, {dates}) AS o(user_id, fingerprint, obtained_at)
            ON CONFLICT (user_id, fingerprint) DO NOTHING
            """, cancellationToken);
    }

    public Task<bool> HasAny(Guid userId, CancellationToken cancellationToken) =>
        db.ObtainedPostings.AnyAsync(o => o.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<string>> Find(Guid userId, IReadOnlyList<string> fingerprints, CancellationToken cancellationToken) =>
        await db.ObtainedPostings.AsNoTracking()
            .Where(o => o.UserId == userId && fingerprints.Contains(o.Fingerprint))
            .Select(o => o.Fingerprint)
            .ToListAsync(cancellationToken);
}