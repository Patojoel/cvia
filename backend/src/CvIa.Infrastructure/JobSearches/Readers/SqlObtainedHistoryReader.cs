using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobSearches.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Readers;

/// <summary>La reprise de l'exploitant lit tous les comptes : aucun filtre <c>user_id</c>, mais chaque jointure le tient.</summary>
internal sealed class SqlObtainedHistoryReader(CvIaDbContext db) : IObtainedHistory
{
    public async Task<IReadOnlyList<PastOffer>> Read(bool fromAlerts, Guid after, int take, CancellationToken cancellationToken)
    {
        // Des alertes, seulement les offres montrées : les trop lointaines n'ont jamais été données.
        var sql = fromAlerts ? AlertOffers(after, take) : SearchResults(after, take);
        var rows = await db.Database.SqlQuery<Row>(sql).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new PastOffer(
            row.Id, row.UserId, row.CountryCode, JobSearchJson.Deserialize<JobPosting>(row.Posting), row.ObtainedAt))];
    }

    private static FormattableString AlertOffers(Guid after, int take) => $"""
                SELECT o.id, o.user_id, u.country_code::text AS country_code, o.posting::text AS posting, o.found_at AS obtained_at
                FROM job_alert_offers o
                JOIN job_alerts a ON a.id = o.alert_id AND a.user_id = o.user_id
                JOIN users u ON u.id = o.user_id
                WHERE o.id > {after}
                  AND (o.level = {OfferFitLevels.VeryClose} OR (o.level = {OfferFitLevels.Close} AND a.min_level = {OfferFitLevels.Close}))
                ORDER BY o.id
                LIMIT {take}
                """;

    private static FormattableString SearchResults(Guid after, int take) => $"""
                SELECT r.id, r.user_id, coalesce(s.query->>'countryCode', '') AS country_code, r.posting::text AS posting,
                       s.requested_at AS obtained_at
                FROM job_search_results r
                JOIN job_searches s ON s.id = r.search_id AND s.user_id = r.user_id
                WHERE r.id > {after}
                ORDER BY r.id
                LIMIT {take}
                """;

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string CountryCode { get; set; } = "";
        public string Posting { get; set; } = "";
        public DateTimeOffset ObtainedAt { get; set; }
    }
}