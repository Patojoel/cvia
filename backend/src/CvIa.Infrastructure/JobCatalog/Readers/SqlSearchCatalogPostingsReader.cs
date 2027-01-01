using CvIa.Application.JobCatalog.Queries.SearchCatalogPostings;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>
/// Des annonces publiques, sans propriétaire : aucun filtre <c>user_id</c>. Le contact n'est pas lu : seulement s'il existe. Contesté, il
/// est gardé vide : il n'existe pas.
/// </summary>
internal sealed class SqlSearchCatalogPostingsReader(CvIaDbContext db) : ISearchCatalogPostingsReader
{
    private const int Most = 20;

    public async Task<CatalogPostingsReadModel> Read(SearchCatalogPostingsQuery query, CancellationToken cancellationToken)
    {
        var pattern = $"%{Literal(query.Text)}%";
        // Une adresse se cherche dans les pages, un titre dans les annonces.
        var isAddress = query.Text.StartsWith("http", StringComparison.OrdinalIgnoreCase);
        var postings = await db.Database.SqlQuery<CatalogPostingReadModel>($"""
            WITH found AS (
                SELECT j.id, j.country_code, j.posted_on
                FROM job_postings j
                JOIN job_posting_contents c ON c.posting_id = j.id
                WHERE NOT {isAddress} AND j.country_code = {query.CountryCode} AND c.sheet ->> 'title' ILIKE {pattern} ESCAPE '\'
                UNION
                SELECT j.id, j.country_code, j.posted_on
                FROM source_pages p
                JOIN source_page_readings r ON r.page_id = p.id
                JOIN job_postings j ON j.id = r.posting_id
                WHERE {isAddress} AND j.country_code = {query.CountryCode} AND p.url ILIKE {pattern} ESCAPE '\'),
            kept AS (
                SELECT id, country_code, posted_on FROM found ORDER BY posted_on DESC NULLS LAST, id DESC LIMIT {Most})
            SELECT k.id AS id, c.sheet ->> 'title' AS title, c.sheet ->> 'company' AS company, c.sheet ->> 'location' AS city,
                   k.country_code AS country_code, s.id AS source_id, s.name AS source_name, k.posted_on AS posted_on,
                   c.added_on AS added_on,
                   EXISTS (SELECT 1 FROM job_posting_contacts t
                           WHERE t.posting_id = k.id AND (t.email IS NOT NULL OR t.phone IS NOT NULL)) AS has_contact
            FROM kept k
            JOIN job_posting_contents c ON c.posting_id = k.id
            JOIN LATERAL (
                SELECT p.source_id
                FROM source_page_readings r
                JOIN source_pages p ON p.id = r.page_id
                WHERE r.posting_id = k.id
                ORDER BY (r.reason = 'copy') IS TRUE, p.first_seen_on, p.id
                LIMIT 1) o ON TRUE
            JOIN job_sources s ON s.id = o.source_id
            ORDER BY k.posted_on DESC NULLS LAST, k.id DESC
            """).ToListAsync(cancellationToken);
        return new CatalogPostingsReadModel(postings);
    }

    // « % », « _ » et « \ » sont cherchés comme du texte.
    private static string Literal(string text) => text
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);
}