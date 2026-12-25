using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetMyProjectDescription;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Portfolios.Readers;

/// <summary>Le portfolio, ses projets et les ids de leurs images : SQL pur paramétré, chaque table filtrée par le compte.</summary>
internal sealed class SqlMyPortfolioReader(CvIaDbContext db) : IMyPortfolioReader
{
    public async Task<PortfolioReadModel?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Row>($"""
            SELECT f.template AS template, f.intro AS intro, p.id AS project_id, p.title AS title, p.role AS role, p.description AS description,
                   p.links AS links,
                   ARRAY(SELECT i.id FROM portfolio_images i WHERE i.project_id = p.id AND i.user_id = {userId} ORDER BY i.position) AS image_ids
            FROM portfolios f
            LEFT JOIN portfolio_projects p ON p.user_id = f.user_id AND p.user_id = {userId}
            WHERE f.user_id = {userId}
            ORDER BY p.position
            """).ToListAsync(cancellationToken);
        return rows.Count == 0
            ? null
            : new PortfolioReadModel(
                rows[0].Template, rows[0].Intro,
                [.. rows.Where(r => r.ProjectId is not null).Select(r => new PortfolioProjectReadModel(
                    r.ProjectId!.Value, r.Title ?? "", r.Role ?? "", r.Description ?? "", r.Links ?? [], r.ImageIds ?? []))],
                IsSaved: true);
    }

    private sealed class Row
    {
        public string Template { get; set; } = "";
        public string Intro { get; set; } = "";
        public Guid? ProjectId { get; set; }
        public string? Title { get; set; }
        public string? Role { get; set; }
        public string? Description { get; set; }
        public string[]? Links { get; set; }
        public Guid[]? ImageIds { get; set; }
    }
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