using System.Text.Json;

using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>Des annonces publiques, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class EfCatalogPostingRepository(CvIaDbContext db) : ICatalogPostingRepository
{
    private static readonly JsonSerializerOptions Sheet = new(JsonSerializerDefaults.Web);

    public Task<bool> IsRemoved(string fingerprint, DateOnly since, CancellationToken cancellationToken)
    {
        var from = new DateTimeOffset(since, TimeOnly.MinValue, TimeSpan.Zero);
        return db.RemovedPostings.AnyAsync(r => r.Fingerprint == fingerprint && r.RemovedAt >= from, cancellationToken);
    }

    public Task<Guid?> FindByFingerprint(string fingerprint, CancellationToken cancellationToken) =>
        db.JobPostingFingerprints.Where(f => f.Fingerprint == fingerprint)
            .Select(f => (Guid?)f.PostingId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<KeptPosting> Get(Guid id, CancellationToken cancellationToken)
    {
        var country = await db.JobPostings.Where(p => p.Id == id).Select(p => p.CountryCode).SingleAsync(cancellationToken);
        var content = await db.JobPostingContents.AsNoTracking().SingleAsync(c => c.PostingId == id, cancellationToken);
        var contact = await db.JobPostingContacts.AsNoTracking().SingleOrDefaultAsync(c => c.PostingId == id, cancellationToken);
        return new KeptPosting(
            CatalogPosting.FingerprintOf(country, SheetOf(content), content.Body),
            contact is null ? null : new PostingContact(contact.Email, contact.Phone));
    }

    public async Task Add(
        Guid id, CatalogPosting posting, IReadOnlyList<string> searchWords, DateOnly addedOn, CancellationToken cancellationToken)
    {
        var record = db.JobPostings.Add(new JobPostingRecord { Id = id, CountryCode = posting.CountryCode }).Entity;
        Copy(posting, record, searchWords);
        var content = db.JobPostingContents.Add(new JobPostingContentRecord { PostingId = id, AddedOn = addedOn }).Entity;
        Copy(posting, content);
        await SaveContact(id, PostingContact.Of(posting), cancellationToken);
        await TakeFingerprint(id, posting.Fingerprint, cancellationToken);
    }

    public async Task Replace(Guid id, CatalogPosting posting, IReadOnlyList<string> searchWords, CancellationToken cancellationToken)
    {
        var record = await db.JobPostings.SingleAsync(p => p.Id == id, cancellationToken);
        var (postedOn, visibleUntil) = (record.PostedOn, record.VisibleUntil);
        Copy(posting, record, searchWords);
        if (posting.PostedOn is null && postedOn is not null)
        {
            record.PostedOn = postedOn;
            record.VisibleUntil = posting.Sheet.Deadline is null ? visibleUntil : posting.VisibleUntil;
        }

        Copy(posting, await db.JobPostingContents.SingleAsync(c => c.PostingId == id, cancellationToken));
        await TakeFingerprint(id, posting.Fingerprint, cancellationToken);
    }

    public Task CarryObtained(Guid id, string fingerprint, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO obtained_postings (user_id, fingerprint, obtained_at)
            SELECT o.user_id, {fingerprint}, min(o.obtained_at)
            FROM obtained_postings o
            JOIN job_posting_fingerprints f ON f.fingerprint = o.fingerprint
            WHERE f.posting_id = {id}
            GROUP BY o.user_id
            ON CONFLICT (user_id, fingerprint) DO NOTHING
            """, cancellationToken);

    public async Task SaveContact(Guid id, PostingContact? contact, CancellationToken cancellationToken)
    {
        var record = await db.JobPostingContacts.SingleOrDefaultAsync(c => c.PostingId == id, cancellationToken);
        if (contact is null)
        {
            if (record is not null)
            {
                db.JobPostingContacts.Remove(record);
            }

            return;
        }

        record ??= db.JobPostingContacts.Add(new JobPostingContactRecord { PostingId = id }).Entity;
        record.Email = contact.Email;
        record.Phone = contact.Phone;
    }

    public Task AddFingerprint(Guid id, string fingerprint, CancellationToken cancellationToken)
    {
        db.JobPostingFingerprints.Add(new JobPostingFingerprintRecord { Fingerprint = fingerprint, PostingId = id });
        return Task.CompletedTask;
    }

    // Les textes, le contact et les empreintes partent avec l'annonce, par la base.
    public Task Remove(Guid id, CancellationToken cancellationToken) =>
        db.JobPostings.Where(p => p.Id == id).ExecuteDeleteAsync(cancellationToken);

    public Task AddTrades(Guid id, IReadOnlyList<string> tradeCodes, CancellationToken cancellationToken)
    {
        string[] words = [.. tradeCodes.Select(CatalogSearchWords.Trade)];
        return db.Database.ExecuteSqlAsync($"""
            UPDATE job_postings SET search_words = ARRAY(SELECT DISTINCT unnest(search_words || {words})) WHERE id = {id}
            """, cancellationToken);
    }

    // Encore prise par une annonce devenue un autre poste, l'empreinte la quitte.
    private async Task TakeFingerprint(Guid id, string fingerprint, CancellationToken cancellationToken)
    {
        var record = await db.JobPostingFingerprints.SingleOrDefaultAsync(f => f.Fingerprint == fingerprint, cancellationToken)
            ?? db.JobPostingFingerprints.Add(new JobPostingFingerprintRecord { Fingerprint = fingerprint }).Entity;
        record.PostingId = id;
    }

    private static JobOfferSheet SheetOf(JobPostingContentRecord content) =>
        JsonSerializer.Deserialize<JobOfferSheet>(content.Sheet, Sheet)!;

    private static void Copy(CatalogPosting posting, JobPostingRecord record, IReadOnlyList<string> searchWords)
    {
        record.IsRemote = posting.IsRemote;
        record.ResidentsOnly = posting.IsResidentsOnly;
        record.SearchWords = [.. searchWords];
        record.PostedOn = posting.PostedOn;
        record.VisibleUntil = posting.VisibleUntil;
    }

    private static void Copy(CatalogPosting posting, JobPostingContentRecord record)
    {
        record.Sheet = JsonSerializer.Serialize(posting.Sheet, Sheet);
        record.Body = posting.Body;
        record.Salary = posting.Salary;
    }
}