using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>Des pages publiques, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class EfSourceReadingRepository(CvIaDbContext db) : ISourceReadingRepository
{
    public async Task<bool> HoldSource(Guid sourceId, CancellationToken cancellationToken)
    {
        // Le verrou d'abord : l'étape se lit ensuite, une écriture d'écart finie comprise.
        await db.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM job_sources WHERE id = {sourceId} FOR SHARE""")
            .ToListAsync(cancellationToken);
        var step = await db.JobSourceCompletedSteps
            .Where(s => s.SourceId == sourceId && s.Outcome == "confirmed")
            .OrderByDescending(s => s.CompletedAt)
            .ThenByDescending(s => s.StateId)
            .Select(s => s.Step)
            .FirstOrDefaultAsync(cancellationToken);
        return step != SourceSteps.Discarded;
    }

    public async Task<bool> HoldPage(Guid pageId, CancellationToken cancellationToken) =>
        await db.SourcePages.Where(p => p.Id == pageId).Select(p => (Guid?)p.SourceId).SingleOrDefaultAsync(cancellationToken)
            is { } sourceId
        && await HoldSource(sourceId, cancellationToken)
        // Effacée pendant l'attente du verrou.
        && await db.SourcePages.AnyAsync(p => p.Id == pageId, cancellationToken);

    public async Task<OpenedReading> Open(
        Guid id, Guid sourceId, DateOnly night, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var existing = await db.SourceReadings.AsNoTracking()
            .Where(r => r.SourceId == sourceId && r.Night == night)
            .Select(r => (Guid?)r.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is not { } reading)
        {
            // Écrite aussitôt : les comptes, en SQL direct, la désignent dans la même transaction.
            await db.Database.ExecuteSqlAsync(
                $"INSERT INTO source_readings (id, source_id, night, requested_at) VALUES ({id}, {sourceId}, {night}, {at})",
                cancellationToken);
            return new OpenedReading(id, IsListed: false, IsCompleted: false);
        }

        return new OpenedReading(
            reading,
            await db.SourceReadingCounts.AnyAsync(
                c => c.ReadingId == reading && c.Kind == ReadingCounts.Listed, cancellationToken),
            await db.SourceReadingCompletedSteps.AnyAsync(s => s.ReadingId == reading, cancellationToken));
    }

    public Task SaveList(Guid sourceId, DateOnly night, IReadOnlyList<ListedPage> pages, CancellationToken cancellationToken)
    {
        Guid[] ids = [.. pages.Select(p => p.Id)];
        string[] urls = [.. pages.Select(p => p.Url)];
        string[] hashes = [.. pages.Select(p => p.ListHash)];
        DateOnly?[] dates = [.. pages.Select(p => p.ListedOn)];
        return db.Database.ExecuteSqlAsync($"""
            INSERT INTO source_pages (id, source_id, url, list_hash, listed_on, first_seen_on, last_seen_on)
            SELECT p.id, {sourceId}, p.url, p.list_hash, p.listed_on, {night}, {night}
            FROM unnest({ids}, {urls}, {hashes}, {dates}) AS p(id, url, list_hash, listed_on)
            ON CONFLICT (source_id, url) DO UPDATE
            SET list_hash = excluded.list_hash, listed_on = excluded.listed_on, last_seen_on = excluded.last_seen_on
            """, cancellationToken);
    }

    public Task SetCount(Guid readingId, string kind, int number, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO source_reading_counts (reading_id, kind, number) VALUES ({readingId}, {kind}, {number})
            ON CONFLICT (reading_id, kind) DO UPDATE SET number = excluded.number
            """, cancellationToken);

    public Task AddCount(Guid readingId, string kind, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO source_reading_counts (reading_id, kind, number) VALUES ({readingId}, {kind}, 1)
            ON CONFLICT (reading_id, kind) DO UPDATE SET number = source_reading_counts.number + 1
            """, cancellationToken);

    public async Task<PageReading?> Last(Guid pageId, CancellationToken cancellationToken) =>
        await db.SourcePageReadings.AsNoTracking()
            .Where(r => r.PageId == pageId)
            .OrderByDescending(r => r.Night)
            .Select(r => new PageReading(r.PageId, r.Night, r.ListHash, r.ContentHash, r.Outcome, r.Reason, r.PostingId))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> FailedNights(Guid pageId, string listHash, DateOnly before, CancellationToken cancellationToken) =>
        db.SourcePageReadings.CountAsync(
            r => r.PageId == pageId && r.ListHash == listHash && r.Outcome == PageOutcomes.Failed && r.Night < before,
            cancellationToken);

    public Task<bool> IsCopied(Guid postingId, Guid pageId, CancellationToken cancellationToken) =>
        OthersCarrying(postingId, pageId).AnyAsync(cancellationToken);

    public Task ForgetCopies(Guid postingId, Guid pageId, CancellationToken cancellationToken)
    {
        var copies = OthersCarrying(postingId, pageId).Select(r => r.PageId);
        return db.SourcePageReadings.Where(r => copies.Contains(r.PageId)).ExecuteDeleteAsync(cancellationToken);
    }

    // Une page porte l'annonce de sa dernière lecture. Celle qu'elle a portée un jour ne la concerne plus.
    private IQueryable<SourcePageReadingRecord> OthersCarrying(Guid postingId, Guid pageId) =>
        db.SourcePageReadings.Where(r => r.PostingId == postingId && r.PageId != pageId
            && !db.SourcePageReadings.Any(n => n.PageId == r.PageId && n.Night > r.Night));

    // Une page relue la même nuit (liste changée après une reprise) remplace sa ligne.
    public async Task Save(PageReading reading, CancellationToken cancellationToken)
    {
        var record = await db.SourcePageReadings.SingleOrDefaultAsync(
                r => r.PageId == reading.PageId && r.Night == reading.Night, cancellationToken)
            ?? db.SourcePageReadings.Add(new SourcePageReadingRecord { PageId = reading.PageId, Night = reading.Night }).Entity;
        record.ListHash = reading.ListHash;
        record.ContentHash = reading.ContentHash;
        record.Outcome = reading.Outcome;
        record.Reason = reading.Reason;
        record.PostingId = reading.PostingId;
    }

    public async Task Complete(
        Guid readingId, string outcome, string? reason, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (!await db.SourceReadingCompletedSteps.AnyAsync(s => s.ReadingId == readingId, cancellationToken))
        {
            db.SourceReadingCompletedSteps.Add(new SourceReadingCompletedStepRecord
            {
                ReadingId = readingId,
                Outcome = outcome,
                Reason = reason,
                CompletedAt = at,
            });
        }
    }
}