using CvIa.Domain.Portfolios;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Portfolios.Persistence;

internal sealed class EfProjectDescriptionRepository(CvIaDbContext db) : IProjectDescriptionRepository
{
    public async Task<ProjectDescription?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var record = await db.ProjectDescriptions.SingleOrDefaultAsync(d => d.Id == id && d.UserId == userId, cancellationToken);
        return record is null ? null : ProjectDescription.Restore(record.Id, record.UserId, record.JobId, record.Text);
    }

    public Task Save(ProjectDescription description, CancellationToken cancellationToken)
    {
        if (description.IsNew)
        {
            db.ProjectDescriptions.Add(new ProjectDescriptionRecord
            {
                Id = description.Id,
                UserId = description.UserId,
                JobId = description.JobId,
                Text = description.Text,
            });
        }
        else
        {
            db.ProjectDescriptions.Local.Single(d => d.Id == description.Id).Text = description.Text;
        }

        return Task.CompletedTask;
    }

    public async Task DeleteAll(Guid userId, CancellationToken cancellationToken) =>
        db.ProjectDescriptions.RemoveRange(await db.ProjectDescriptions.Where(d => d.UserId == userId).ToListAsync(cancellationToken));
}