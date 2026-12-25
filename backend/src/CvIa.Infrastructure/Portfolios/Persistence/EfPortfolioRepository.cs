using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Portfolios.Persistence;

/// <summary>
/// Le portfolio, ses projets et la liste de ses images, verrou optimiste sur <c>portfolios</c>. Le contenu des images n'est jamais relu : une
/// image s'ajoute ou s'efface.
/// </summary>
internal sealed class EfPortfolioRepository(CvIaDbContext db, OutboxWriter outbox) : IPortfolioRepository
{
    private Dictionary<Guid, (Guid ProjectId, int Position)> _images = [];

    public async Task<Portfolio?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.Portfolios.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var projects = await db.PortfolioProjects.Where(p => p.UserId == userId).OrderBy(p => p.Position).ToListAsync(cancellationToken);
        var images = await db.PortfolioImages.AsNoTracking()
            .Where(i => i.UserId == userId)
            .OrderBy(i => i.Position)
            .Select(i => new { i.Id, i.ProjectId, i.Position })
            .ToListAsync(cancellationToken);
        _images = images.ToDictionary(i => i.Id, i => (i.ProjectId, i.Position));
        var ofProject = images.ToLookup(i => i.ProjectId, i => new PortfolioImage(i.Id));
        return Portfolio.Restore(
            record.UserId, record.Template, record.Intro,
            projects.Select(p => new PortfolioProject(p.Id, p.Title, p.Role, p.Description, p.Links, [.. ofProject[p.Id]])),
            record.UpdatedAt, record.Version);
    }

    public Task Save(Portfolio portfolio, CancellationToken cancellationToken)
    {
        SaveRoot(portfolio);
        SaveProjects(portfolio);
        SaveImages(portfolio);
        return Task.CompletedTask;
    }

    public Task Delete(Portfolio portfolio, CancellationToken cancellationToken)
    {
        var record = db.Portfolios.Local.Single(p => p.UserId == portfolio.UserId);
        db.Entry(record).Property(p => p.Version).OriginalValue = portfolio.Version;
        db.Portfolios.Remove(record);
        outbox.Add(portfolio.PullEvents());
        return Task.CompletedTask;
    }

    private void SaveRoot(Portfolio portfolio)
    {
        PortfolioRecord record;
        if (portfolio.IsNew)
        {
            record = new PortfolioRecord { UserId = portfolio.UserId, Version = 0 };
            db.Portfolios.Add(record);
        }
        else
        {
            record = db.Portfolios.Local.Single(p => p.UserId == portfolio.UserId);
            db.Entry(record).Property(p => p.Version).OriginalValue = portfolio.Version;
            record.Version = portfolio.Version + 1;
        }

        record.Template = portfolio.Template;
        record.Intro = portfolio.Intro;
        record.UpdatedAt = portfolio.UpdatedAt;
    }

    private void SaveProjects(Portfolio portfolio)
    {
        var known = db.PortfolioProjects.Local.Where(p => p.UserId == portfolio.UserId).ToDictionary(p => p.Id);
        foreach (var (project, position) in portfolio.Projects.Select((project, position) => (project, position)))
        {
            if (!known.Remove(project.Id, out var record))
            {
                record = new PortfolioProjectRecord { Id = project.Id, UserId = portfolio.UserId };
                db.PortfolioProjects.Add(record);
            }

            record.Position = position;
            record.Title = project.Title;
            record.Role = project.Role;
            record.Description = project.Description;
            record.Links = [.. project.Links];
        }

        db.PortfolioProjects.RemoveRange(known.Values);
    }

    // Les images d'un projet retiré partent avec lui (cascade en base) : les effacer ici aussi toucherait des lignes déjà parties.
    private void SaveImages(Portfolio portfolio)
    {
        var next = _images.Count == 0 ? 0 : _images.Values.Max(i => i.Position) + 1;
        var kept = new HashSet<Guid>();
        foreach (var project in portfolio.Projects)
        {
            foreach (var image in project.Images)
            {
                kept.Add(image.Id);
                if (image.NewContent is { } content)
                {
                    db.PortfolioImages.Add(new PortfolioImageRecord
                    {
                        Id = image.Id,
                        UserId = portfolio.UserId,
                        ProjectId = project.Id,
                        Position = next++,
                        Content = content,
                    });
                }
            }
        }

        var projects = portfolio.Projects.Select(p => p.Id).ToHashSet();
        db.PortfolioImages.RemoveRange(
            _images.Where(i => !kept.Contains(i.Key) && projects.Contains(i.Value.ProjectId)).Select(i => new PortfolioImageRecord { Id = i.Key }));
    }
}