using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>Des annonces publiques, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class EfPublishedPostingRepository(CvIaDbContext db, ICatalogPostingRepository postings, OutboxWriter outbox)
    : IPublishedPostingRepository
{
    public async Task<PublishedPosting> Get(Guid id, CancellationToken cancellationToken)
    {
        // Verrouillée : la nuit ne peut plus lui ajouter une empreinte avant qu'elles soient toutes gardées.
        var found = await db.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM job_postings WHERE id = {id} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        if (found.Count == 0)
        {
            throw new JobPostingNotFound();
        }

        var title = await db.Database.SqlQuery<string>(
                $"""SELECT sheet ->> 'title' AS "Value" FROM job_posting_contents WHERE posting_id = {id}""")
            .ToListAsync(cancellationToken);
        return new PublishedPosting(id, (await postings.Get(id, cancellationToken)).Fingerprint, title[0]);
    }

    public async Task Remove(PublishedPosting posting, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO removed_postings (fingerprint, removed_at) VALUES ({posting.Fingerprint}, {at})
            ON CONFLICT (fingerprint) DO UPDATE SET removed_at = excluded.removed_at
            """, cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            UPDATE source_page_readings r
            SET outcome = 'removed', reason = NULL, posting_id = NULL
            WHERE r.posting_id = {posting.Id}
              AND NOT EXISTS (SELECT 1 FROM source_page_readings n WHERE n.page_id = r.page_id AND n.night > r.night)
            """, cancellationToken);
        await db.JobPostings.Where(p => p.Id == posting.Id).ExecuteDeleteAsync(cancellationToken);
        outbox.Add(posting.PullEvents());
    }
}