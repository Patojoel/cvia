using CvIa.Application.Sharing.Queries;
using CvIa.Application.Sharing.Queries.ListMyPublicLinks;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Sharing.Readers;

/// <summary>Les liens du compte et le titre du CV adapté montré : SQL pur paramétré, chaque table filtrée par le compte du jeton.</summary>
internal sealed class SqlMyPublicLinksReader(CvIaDbContext db) : IMyPublicLinksReader
{
    public async Task<IReadOnlyList<PublicLinkReadModel>> List(Guid userId, CancellationToken cancellationToken) =>
        await db.Database.SqlQuery<PublicLinkReadModel>($"""
            SELECT l.id AS id, l.kind AS kind, l.tailored_cv_id AS tailored_cv_id, t.title AS title, l.token AS token,
                   l.shows_phone AS shows_phone, l.created_at AS created_at
            FROM public_links l
            LEFT JOIN tailored_cvs t ON t.id = l.tailored_cv_id AND t.user_id = {userId}
            WHERE l.user_id = {userId}
            ORDER BY l.created_at DESC, l.id
            """).ToListAsync(cancellationToken);
}

/// <summary>Par le jeton seul, sans compte : c'est lui qui donne l'accès (exception notée dans docs/domains.md).</summary>
internal sealed class EfPublicPageReader(CvIaDbContext db) : IPublicPageReader
{
    public Task<PublicPageRow?> Find(string token, CancellationToken cancellationToken) =>
        db.PublicLinks.AsNoTracking()
            .Where(l => l.Token == token)
            .Select(l => new PublicPageRow(l.UserId, l.Kind, l.TailoredCvId, l.ShowsPhone))
            .SingleOrDefaultAsync(cancellationToken);
}