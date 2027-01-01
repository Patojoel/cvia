using CvIa.Application.JobCatalog.Queries.GetJobCatalogOverview;
using CvIa.Application.JobCatalog.Queries.ListJobSources;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Des sites publics, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class SqlListJobSourcesReader(CvIaDbContext db) : IListJobSourcesReader
{
    private const int PageSize = 50;

    public async Task<JobSourcesReadModel> Read(ListJobSourcesQuery query, CancellationToken cancellationToken)
    {
        // Une ligne de plus que la page dit s'il y en a une suivante. « after » d'un autre pays ou inconnu : page vide.
        var sources = await db.Database.SqlQuery<JobSourceReadModel>($"""
            SELECT s.id AS id, s.name AS name, s.category AS category, s.site_url AS site_url,
                   a.list_url AS list_url, a.mode AS mode, st.step AS step, st.completed_at AS step_since, st.reason AS reason,
                   0 AS open_postings, NULL::date AS last_read_on, 0 AS failed_nights, NULL::text AS failure_reason
            FROM job_sources s
            JOIN job_source_accesses a ON a.source_id = s.id
            JOIN LATERAL (
                SELECT c.step, c.completed_at, r.reason
                FROM job_source_completed_steps c
                JOIN job_source_states r ON r.id = c.state_id
                WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                ORDER BY c.completed_at DESC, c.state_id DESC
                LIMIT 1) st ON TRUE
            WHERE s.country_code = {query.CountryCode}
              AND ({query.Step}::text IS NULL OR st.step = {query.Step})
              AND ({query.After}::uuid IS NULL
                   OR (s.name, s.id) > (SELECT b.name, b.id FROM job_sources b WHERE b.id = {query.After} AND b.country_code = {query.CountryCode}))
            ORDER BY s.name, s.id
            LIMIT {PageSize + 1}
            """).ToListAsync(cancellationToken);

        var counts = (await db.Database.SqlQuery<JobSourceStepCountsReadModel>($"""
            SELECT count(*) FILTER (WHERE st.step = 'to_check')::int AS to_check,
                   count(*) FILTER (WHERE st.step = 'active')::int AS active,
                   count(*) FILTER (WHERE st.step = 'stopped')::int AS stopped,
                   count(*) FILTER (WHERE st.step = 'broken')::int AS broken,
                   count(*) FILTER (WHERE st.step = 'discarded')::int AS discarded
            FROM job_sources s
            JOIN LATERAL (
                SELECT c.step
                FROM job_source_completed_steps c
                WHERE c.source_id = s.id AND c.outcome = 'confirmed'
                ORDER BY c.completed_at DESC, c.state_id DESC
                LIMIT 1) st ON TRUE
            WHERE s.country_code = {query.CountryCode}
            """).ToListAsync(cancellationToken))[0];

        var page = sources.Take(PageSize).ToList();
        return new JobSourcesReadModel(page, counts, sources.Count > PageSize ? page[^1].Id : null);
    }
}