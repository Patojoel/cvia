using CvIa.Application.Cv;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>Une amélioration s'insère une fois et ne change plus.</summary>
internal sealed class EfCvImprovementRepository(CvIaDbContext db) : ICvImprovementRepository
{
    public Task Add(CvImprovement improvement, CancellationToken cancellationToken)
    {
        db.CvImprovements.Add(new CvImprovementRecord
        {
            Id = improvement.Id,
            UserId = improvement.UserId,
            Sections = string.Join(',', improvement.Sections.Select(CvImprovementRules.Code)),
            Content = CvDocumentJson.SerializeMany(improvement.Proposals),
            SchemaVersion = CvDocument.SchemaVersion,
            CreatedAt = improvement.CreatedAt,
        });
        return Task.CompletedTask;
    }

    public async Task DeleteOfOwner(Guid userId, CancellationToken cancellationToken)
    {
        var records = await db.CvImprovements.Where(i => i.UserId == userId).ToListAsync(cancellationToken);
        db.CvImprovements.RemoveRange(records);
    }
}