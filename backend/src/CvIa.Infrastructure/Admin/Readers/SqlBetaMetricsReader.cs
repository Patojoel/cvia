using CvIa.Application.Admin.Queries.GetBetaMetrics;
using CvIa.Domain.Admin;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Admin.Readers;

/// <summary>
/// Lecture d'administration, tous comptes : aucun filtre user_id, seuls des nombres sortent. Le pays et la langue sont ceux du compte
/// aujourd'hui ; les comptes effacés ne comptent plus.
/// </summary>
internal sealed class SqlBetaMetricsReader(CvIaDbContext db) : IBetaMetricsReader
{
    public async Task<BetaCounts> Counts(GetBetaMetricsQuery filter, CancellationToken cancellationToken)
    {
        var (from, to, country, language) = (filter.From, filter.To, filter.CountryCode, filter.Language);

        // Les payeurs sont calculés une fois, puis joints : une sous-requête par inscrit relirait les paiements à chaque ligne.
        var cohort = (await db.Database.SqlQuery<Cohort>($"""
            WITH payers AS (
                SELECT DISTINCT p.user_id
                FROM payment_completed_steps s
                JOIN payments p ON p.id = s.payment_id
                WHERE s.outcome = 'confirmed'
            )
            SELECT count(*)::int AS registered,
                   (count(g.user_id))::int AS activated,
                   (count(y.user_id))::int AS converted,
                   (count(f.user_id))::int AS referred
            FROM user_registrations r
            JOIN users u ON u.id = r.user_id
            LEFT JOIN global_cvs g ON g.user_id = u.id
            LEFT JOIN payers y ON y.user_id = u.id
            LEFT JOIN referrals f ON f.user_id = u.id
            WHERE r.terms_accepted_at >= {from} AND r.terms_accepted_at < {to}
              AND ({country}::text IS NULL OR u.country_code = {country})
              AND ({language}::text IS NULL OR u.ui_language = {language})
            """).ToListAsync(cancellationToken)).Single();

        var repurchase = (await db.Database.SqlQuery<Repurchase>($"""
            WITH confirmed AS (
                SELECT p.user_id, p.id AS payment_id, s.completed_at
                FROM payment_completed_steps s
                JOIN payments p ON p.id = s.payment_id
                JOIN users u ON u.id = p.user_id
                WHERE s.outcome = 'confirmed'
                  AND ({country}::text IS NULL OR u.country_code = {country})
                  AND ({language}::text IS NULL OR u.ui_language = {language})
            ),
            firsts AS (
                SELECT DISTINCT ON (user_id) user_id, payment_id, completed_at
                FROM confirmed
                ORDER BY user_id, completed_at, payment_id
            )
            SELECT count(*)::int AS first_time_payers,
                   (count(*) FILTER (WHERE EXISTS (
                       SELECT 1 FROM confirmed c
                       WHERE c.user_id = f.user_id AND c.payment_id <> f.payment_id
                         AND c.completed_at <= f.completed_at + interval '60 days')))::int AS repurchasers
            FROM firsts f
            WHERE f.completed_at >= {from} AND f.completed_at < {to}
            """).ToListAsync(cancellationToken)).Single();

        var usage = (await db.Database.SqlQuery<Usage>($"""
            WITH payers AS (
                SELECT DISTINCT p.user_id
                FROM payment_completed_steps s
                JOIN payments p ON p.id = s.payment_id
                JOIN users u ON u.id = p.user_id
                WHERE s.outcome = 'confirmed' AND s.completed_at < {to}
                  AND ({country}::text IS NULL OR u.country_code = {country})
                  AND ({language}::text IS NULL OR u.ui_language = {language})
            )
            SELECT (SELECT count(*) FROM payers)::int AS payers,
                   (SELECT count(*)
                    FROM tailored_cvs t
                    JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id
                    JOIN payers y ON y.user_id = t.user_id
                    WHERE t.created_at >= {from} AND t.created_at < {to})::int AS tailored_cvs
            """).ToListAsync(cancellationToken)).Single();

        var links = (await db.Database.SqlQuery<Links>($"""
            SELECT count(*)::int AS finished, (count(*) FILTER (WHERE s.outcome = 'failed'))::int AS failed
            FROM job_offers o
            JOIN ai_jobs j ON j.id = o.job_id
            JOIN ai_job_completed_steps s ON s.job_id = j.id
            JOIN users u ON u.id = o.user_id
            WHERE o.source = 'link' AND j.kind = 'offer.read' AND s.completed_at >= {from} AND s.completed_at < {to}
              AND ({country}::text IS NULL OR u.country_code = {country})
              AND ({language}::text IS NULL OR u.ui_language = {language})
            """).ToListAsync(cancellationToken)).Single();

        return new BetaCounts(
            cohort.Registered, cohort.Activated, cohort.Converted, cohort.Referred, repurchase.FirstTimePayers, repurchase.Repurchasers,
            usage.TailoredCvs, usage.Payers, links.Finished, links.Failed);
    }

    public async Task<(long? AiCostUsdMicros, IReadOnlyList<Revenue> Revenue)> Money(
        GetBetaMetricsQuery filter, CancellationToken cancellationToken)
    {
        var (from, to, country, language) = (filter.From, filter.To, filter.CountryCode, filter.Language);

        // UC-082 R7 : un appel abouti sans coût connu rend la somme inconnue, jamais plus petite. Un appel en échec n'a rien à facturer.
        var cost = (await db.Database.SqlQuery<long?>($"""
            SELECT CASE WHEN bool_or(r.cost_usd_micros IS NULL AND r.outcome <> 'provider_failed') THEN NULL
                        ELSE coalesce(sum(r.cost_usd_micros), 0)::bigint END AS "Value"
            FROM ai_calls c
            JOIN ai_call_results r ON r.call_id = c.id
            WHERE c.called_at >= {from} AND c.called_at < {to}
              AND ({country}::text IS NULL OR c.country_code = {country})
              AND ({language}::text IS NULL OR c.ui_language = {language})
            """).ToListAsync(cancellationToken)).Single();

        var rows = await db.Database.SqlQuery<RevenueSum>($"""
            SELECT p.currency::text AS currency, sum(p.amount_minor)::bigint AS amount_minor, max(x.minor_per_usd) AS minor_per_usd
            FROM payment_completed_steps s
            JOIN payments p ON p.id = s.payment_id
            JOIN users u ON u.id = p.user_id
            LEFT JOIN usd_exchange_rates x ON x.currency = p.currency
            WHERE s.outcome = 'confirmed' AND s.completed_at >= {from} AND s.completed_at < {to}
              AND ({country}::text IS NULL OR u.country_code = {country})
              AND ({language}::text IS NULL OR u.ui_language = {language})
            GROUP BY p.currency
            ORDER BY p.currency
            """).ToListAsync(cancellationToken);
        return (cost, [.. rows.Select(row => new Revenue(row.Currency, row.AmountMinor, row.MinorPerUsd))]);
    }

    private sealed class Cohort
    {
        public int Registered { get; set; }
        public int Activated { get; set; }
        public int Converted { get; set; }
        public int Referred { get; set; }
    }

    private sealed class Repurchase
    {
        public int FirstTimePayers { get; set; }
        public int Repurchasers { get; set; }
    }

    private sealed class Usage
    {
        public int Payers { get; set; }
        public int TailoredCvs { get; set; }
    }

    private sealed class Links
    {
        public int Finished { get; set; }
        public int Failed { get; set; }
    }

    private sealed class RevenueSum
    {
        public string Currency { get; set; } = "";
        public long AmountMinor { get; set; }
        public long? MinorPerUsd { get; set; }
    }
}