using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobAlerts.Readers;

internal sealed class SqlMyJobAlertsReader(CvIaDbContext db) : IMyJobAlertsReader
{
    private const int MaxOffers = 50;

    public async Task<IReadOnlyList<JobAlertReadModel>> Alerts(Guid userId, CancellationToken cancellationToken) =>
        await db.JobAlerts.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.CreatedAt)
            .Select(a => new JobAlertReadModel(
                a.Id, a.Job, a.Town, a.ContractType, a.MinLevel, a.CreatedAt, false, new AlertOthers(0, 0)))
            .ToListAsync(cancellationToken);

    public Task<bool> HasPassed(Guid userId, DateOnly day, CancellationToken cancellationToken) =>
        db.DailyNotices.AnyAsync(n => n.UserId == userId && n.Day == day, cancellationToken);

    /// <summary>R4 : la proximité demandée est celle d'aujourd'hui ; la changer montre ou cache aussi les offres déjà trouvées.</summary>
    public async Task<IReadOnlyList<AlertOfferReadModel>> Offers(Guid userId, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<OfferRow>($"""
            SELECT o.id AS id, o.alert_id AS alert_id, o.posting->>'title' AS title, o.posting->>'company' AS company,
                   o.posting->>'location' AS location,
                   CASE WHEN length(o.posting->>'text') < {JobPosting.ShortText} THEN o.posting->>'url' ELSE '' END AS url,
                   CASE WHEN length(o.posting->>'text') < {JobPosting.ShortText} THEN o.posting->>'source' ELSE '' END AS source,
                   (o.posting->>'postedOn')::date AS posted_on, o.level AS level, o.found_at AS found_at, j.id IS NOT NULL AS is_opened
            FROM job_alert_offers o
            JOIN job_alerts a ON a.id = o.alert_id AND a.user_id = {userId}
            LEFT JOIN job_offers j ON j.id = o.id AND j.user_id = {userId}
            WHERE o.user_id = {userId} AND o.found_at >= {since}
              AND (o.level = {OfferFitLevels.VeryClose} OR (o.level = {OfferFitLevels.Close} AND a.min_level = {OfferFitLevels.Close}))
            ORDER BY o.found_at DESC, o.level = {OfferFitLevels.VeryClose} DESC, o.id
            LIMIT {MaxOffers}
            """).ToListAsync(cancellationToken);
        return rows.Select(row => new AlertOfferReadModel(
            row.Id, row.AlertId, row.Title, row.Company, row.Location, row.Url, row.Source, row.PostedOn, row.Level, row.FoundAt, row.IsOpened)).ToList();
    }

    private sealed class OfferRow
    {
        public Guid Id { get; set; }
        public Guid AlertId { get; set; }
        public string Title { get; set; } = "";
        public string Company { get; set; } = "";
        public string Location { get; set; } = "";
        public string Url { get; set; } = "";
        public string Source { get; set; } = "";
        public DateOnly? PostedOn { get; set; }
        public string Level { get; set; } = "";
        public DateTimeOffset FoundAt { get; set; }
        public bool IsOpened { get; set; }
    }
}