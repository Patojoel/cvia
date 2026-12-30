using CvIa.Application.Portfolios.Queries.CheckSiteAddress;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetMyProjectDescription;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolio;
using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Portfolios.Readers;

/// <summary>
/// Le portfolio, son style, son site, ses projets, les ids et les tailles de leurs images : SQL pur paramétré, chaque table filtrée par le compte. Le
/// compte sans portfolio peut garder son site, d'où le départ sur <c>users</c>.
/// </summary>
internal sealed class SqlMyPortfolioReader(CvIaDbContext db) : IMyPortfolioReader
{
    public async Task<MyPortfolioRow?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT f.template AS template, f.headline AS headline, f.intro AS intro,
                   y.palette AS palette, y.hidden_sections AS hidden_sections,
                   w.address AS address, w.shows_phone AS shows_phone, w.is_listed AS is_listed, w.published_at AS published_at,
                   p.id AS project_id, p.title AS title, p.role AS role, c.year AS year, c.place AS place, p.description AS description,
                   p.links AS links,
                   ARRAY(SELECT i.id FROM portfolio_images i WHERE i.project_id = p.id AND i.user_id = {userId} ORDER BY i.position) AS image_ids,
                   ARRAY(SELECT i.width FROM portfolio_images i WHERE i.project_id = p.id AND i.user_id = {userId} ORDER BY i.position) AS image_widths,
                   ARRAY(SELECT i.height FROM portfolio_images i WHERE i.project_id = p.id AND i.user_id = {userId} ORDER BY i.position) AS image_heights
            FROM users u
            LEFT JOIN portfolios f ON f.user_id = u.id AND f.user_id = {userId}
            LEFT JOIN portfolio_styles y ON y.user_id = f.user_id AND y.user_id = {userId}
            LEFT JOIN portfolio_sites w ON w.user_id = u.id AND w.user_id = {userId}
            LEFT JOIN portfolio_projects p ON p.user_id = f.user_id AND p.user_id = {userId}
            LEFT JOIN portfolio_project_facts c ON c.project_id = p.id AND c.user_id = {userId}
            WHERE u.id = {userId}
            ORDER BY p.position
            """).ToListAsync(cancellationToken);
        if (rows.Count == 0 || (rows[0].Template is null && rows[0].Address is null))
        {
            return null;
        }

        var first = rows[0];
        return new MyPortfolioRow(
            first.Template ?? PortfolioTemplates.Mosaique,
            first.Headline ?? "",
            first.Intro ?? "",
            first.Palette is null ? null : new PortfolioStyle(first.Palette, first.HiddenSections ?? []),
            [.. rows.Where(r => r.ProjectId is not null).Select(r => new PortfolioProjectReadModel(
                r.ProjectId!.Value, r.Title ?? "", r.Role ?? "", r.Year ?? "", r.Place ?? "", r.Description ?? "", r.Links ?? [],
                Images(r)))],
            first.Address is null
                ? null
                : new PortfolioSiteReadModel(first.Address, first.PublishedAt is not null, first.ShowsPhone == true, first.IsListed == true));
    }

    private static List<ProjectImageReadModel> Images(Row row) =>
        [.. (row.ImageIds ?? []).Select((id, index) => new ProjectImageReadModel(id, row.ImageWidths![index], row.ImageHeights![index]))];

    private sealed class Row
    {
        public string? Template { get; set; }
        public string? Headline { get; set; }
        public string? Intro { get; set; }
        public string? Palette { get; set; }
        public string[]? HiddenSections { get; set; }
        public string? Address { get; set; }
        public bool? ShowsPhone { get; set; }
        public bool? IsListed { get; set; }
        public DateTimeOffset? PublishedAt { get; set; }
        public Guid? ProjectId { get; set; }
        public string? Title { get; set; }
        public string? Role { get; set; }
        public string? Year { get; set; }
        public string? Place { get; set; }
        public string? Description { get; set; }
        public string[]? Links { get; set; }
        public Guid[]? ImageIds { get; set; }
        public int[]? ImageWidths { get; set; }
        public int[]? ImageHeights { get; set; }
    }
}

/// <summary>
/// UC-110 : par l'adresse seule, sans compte (exception notée dans docs/domains.md) : le site en ligne qui a un projet et un CV global.
/// </summary>
internal sealed class SqlPublicSiteReader(CvIaDbContext db) : IPublicSiteReader
{
    public async Task<PublicSiteRow?> Find(string address, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<PublicSiteRow>($"""
            SELECT w.user_id AS user_id, w.shows_phone AS shows_phone, w.is_listed AS is_listed
            FROM portfolio_sites w
            WHERE w.address = {address} AND w.published_at IS NOT NULL
              AND EXISTS (SELECT 1 FROM portfolio_projects p WHERE p.user_id = w.user_id)
              AND EXISTS (SELECT 1 FROM global_cvs g WHERE g.user_id = w.user_id)
            """).ToListAsync(cancellationToken)).SingleOrDefault();
}

/// <summary>Une table : les adresses de la liste tenues par d'autres comptes.</summary>
internal sealed class EfSiteAddressReader(CvIaDbContext db) : ISiteAddressReader
{
    public async Task<IReadOnlyList<string>> TakenByOthers(
        Guid userId, IReadOnlyList<string> addresses, CancellationToken cancellationToken) =>
        await db.PortfolioSites.AsNoTracking()
            .Where(s => addresses.Contains(s.Address) && s.UserId != userId)
            .Select(s => s.Address)
            .ToListAsync(cancellationToken);
}

internal sealed class EfMyPortfolioImageReader(CvIaDbContext db) : IMyPortfolioImageReader
{
    public Task<PortfolioImageReadModel?> Find(Guid userId, Guid imageId, CancellationToken cancellationToken) =>
        db.PortfolioImages.AsNoTracking()
            .Where(i => i.Id == imageId && i.UserId == userId)
            .Select(i => new PortfolioImageReadModel(i.Content))
            .SingleOrDefaultAsync(cancellationToken);
}

/// <summary>UC-102 : la proposition et sa tâche (SQL pur paramétré), chaque table filtrée par le compte du jeton.</summary>
internal sealed class SqlMyProjectDescriptionReader(CvIaDbContext db) : IMyProjectDescriptionReader
{
    public async Task<ProjectDescriptionRow?> Find(Guid userId, Guid descriptionId, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<ProjectDescriptionRow>($"""
            SELECT d.id AS id, d.text AS text, s.outcome AS outcome, s.error_code AS error_code
            FROM project_descriptions d
            LEFT JOIN ai_job_completed_steps s ON s.job_id = d.job_id AND s.user_id = {userId}
            WHERE d.id = {descriptionId} AND d.user_id = {userId}
            """).ToListAsync(cancellationToken)).SingleOrDefault();
}