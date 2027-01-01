using CvIa.Application.JobApplications.Queries.ListMyOffers;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobApplications.Readers;

/// <summary>
/// UC-113 : les offres trouvées, reçues et données, réunies par leur id, avec le CV adapté prêt et la candidature. SQL pur paramétré, chaque table
/// filtrée par le compte du jeton. Une offre reçue mais trop loin du CV ne se montre pas (UC-103 R4) ; une offre donnée sans fiche est encore
/// en lecture.
/// </summary>
internal sealed class SqlMyOffersReader(CvIaDbContext db) : IMyOffersReader
{
    public async Task<IReadOnlyList<MyOfferRow>> List(Guid userId, int limit, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<MyOfferRow>($"""
            WITH found AS (
                SELECT r.id, 'search' AS origin, r.search_id, r.posting, r.level, r.reason, s.query->>'countryCode' AS country_code,
                       s.requested_at AS added_at
                FROM job_search_results r
                JOIN job_searches s ON s.id = r.search_id AND s.user_id = {userId}
                WHERE r.user_id = {userId}
                UNION ALL
                SELECT o.id, 'alert', NULL::uuid, o.posting, o.level, '', '', o.found_at
                FROM job_alert_offers o
                JOIN job_alerts a ON a.id = o.alert_id AND a.user_id = {userId}
                WHERE o.user_id = {userId}
                  AND (o.level = {OfferFitLevels.VeryClose} OR (o.level = {OfferFitLevels.Close} AND a.min_level = {OfferFitLevels.Close}))
            ),
            given AS (
                SELECT o.id, o.created_at, f.sheet
                FROM job_offers o
                JOIN job_offer_sheets f ON f.offer_id = o.id AND f.user_id = {userId}
                WHERE o.user_id = {userId}
            ),
            listed AS (
                SELECT coalesce(f.id, g.id) AS id, f.origin, f.search_id, f.posting, f.level, f.reason, f.country_code, g.id AS given_id, g.sheet,
                       coalesce(f.added_at, g.created_at) AS added_at
                FROM found f
                FULL JOIN given g ON g.id = f.id
                WHERE NOT EXISTS (SELECT 1 FROM hidden_offers h WHERE h.user_id = {userId} AND h.offer_id = coalesce(f.id, g.id))
                ORDER BY coalesce(f.added_at, g.created_at) DESC, coalesce(f.id, g.id)
                LIMIT {limit}
            )
            SELECT l.id AS id, coalesce(l.origin, 'own') AS origin, l.search_id AS search_id, l.given_id IS NOT NULL AS is_opened,
                   coalesce(nullif(l.sheet->>'title', ''), l.posting->>'title', '') AS title,
                   coalesce(nullif(l.sheet->>'company', ''), l.posting->>'company', '') AS company,
                   coalesce(nullif(l.sheet->>'location', ''), l.posting->>'location', '') AS location,
                   coalesce(l.country_code, '') AS country_code,
                   coalesce((l.posting->>'isRemote')::boolean, false) AS is_remote,
                   (l.posting->>'postedOn')::date AS posted_on, (l.sheet->>'deadline')::date AS deadline, l.added_at AS added_at,
                   -- UC-113 R8 : l'adresse d'une annonce de notre base ne part que si elle est trop courte.
                   CASE WHEN l.posting->>'sheet' IS NOT NULL AND NOT coalesce((l.posting->>'isShort')::boolean, false) THEN ''
                        ELSE coalesce(l.posting->>'url', l.sheet->'contact'->>'url', '') END AS url,
                   l.level AS level, coalesce(l.reason, '') AS reason,
                   cv.id AS tailored_cv_id, a.id AS application_id, step.step AS last_step, step.occurs_at AS occurs_at,
                   coalesce(sent.sends, 0) AS sends, sent.sent_at AS last_sent_at
            FROM listed l
            LEFT JOIN LATERAL (
                SELECT t.id
                FROM tailored_cvs t
                JOIN tailored_cv_contents c ON c.tailored_cv_id = t.id AND c.user_id = {userId}
                WHERE t.offer_id = l.given_id AND t.user_id = {userId}
                ORDER BY (c.language = l.sheet->>'language') DESC NULLS LAST, t.created_at DESC
                LIMIT 1
            ) cv ON true
            LEFT JOIN job_applications a ON a.offer_id = l.given_id AND a.user_id = {userId}
            LEFT JOIN LATERAL (
                SELECT max(x.sent_at) AS sent_at, count(*)::int AS sends
                FROM job_application_sends x
                WHERE x.application_id = a.id AND x.user_id = {userId}
            ) sent ON true
            LEFT JOIN LATERAL (
                SELECT y.step, y.occurs_at
                FROM job_application_steps y
                WHERE y.application_id = a.id AND y.user_id = {userId}
                ORDER BY y.recorded_at DESC, y.id DESC
                LIMIT 1
            ) step ON true
            ORDER BY l.added_at DESC, l.id
            """).ToListAsync(cancellationToken);
}