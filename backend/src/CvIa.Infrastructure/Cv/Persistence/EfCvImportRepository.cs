using CvIa.Application.Cv;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>Un import s'insère une fois et ne change plus.</summary>
internal sealed class EfCvImportRepository(CvIaDbContext db) : ICvImportRepository
{
    public async Task<CvImport?> Find(Guid userId, Guid importId, CancellationToken cancellationToken)
    {
        var record = await db.CvImports.AsNoTracking()
            .SingleOrDefaultAsync(i => i.UserId == userId && i.Id == importId, cancellationToken);
        return record is null ? null : new CvImport(record.Id, record.UserId, CvDocumentJson.Deserialize(record.Content), record.CreatedAt);
    }

    public Task Add(CvImport import, CancellationToken cancellationToken)
    {
        db.CvImports.Add(new CvImportRecord
        {
            Id = import.Id,
            UserId = import.UserId,
            Content = CvDocumentJson.Serialize(import.Document),
            SchemaVersion = CvDocument.SchemaVersion,
            CreatedAt = import.CreatedAt,
        });
        return Task.CompletedTask;
    }

    public async Task DeleteOfOwner(Guid userId, CancellationToken cancellationToken)
    {
        var records = await db.CvImports.Where(i => i.UserId == userId).ToListAsync(cancellationToken);
        db.CvImports.RemoveRange(records);
    }
}