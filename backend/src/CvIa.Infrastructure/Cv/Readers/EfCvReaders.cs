using CvIa.Application.Cv;
using CvIa.Application.Cv.Queries.GetMyCvDraft;
using CvIa.Application.Cv.Queries.GetMyCvImport;
using CvIa.Application.Cv.Queries.GetMyCvImprovement;
using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>UC-035 : une table, filtrée par le compte du jeton.</summary>
internal sealed class EfMyGlobalCvReader(CvIaDbContext db) : IMyGlobalCvReader
{
    public async Task<MyGlobalCvRow?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var row = await db.GlobalCvs.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new { c.Id, c.Content, c.Version, c.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : new MyGlobalCvRow(row.Id, CvDocumentJson.Deserialize(row.Content), row.Version, row.UpdatedAt);
    }
}

/// <summary>UC-031 : une table, clé = le compte du jeton.</summary>
internal sealed class EfMyCvDraftReader(CvIaDbContext db) : IMyCvDraftReader
{
    public async Task<CvDraftReadModel?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var row = await db.CvDrafts.AsNoTracking()
            .Where(d => d.UserId == userId)
            .Select(d => new { d.Content, d.Step, d.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : new CvDraftReadModel(CvDocumentJson.Deserialize(row.Content), row.Step, row.UpdatedAt);
    }
}

/// <summary>UC-034 : une table, filtrée par le compte du jeton (404 pour l'import d'un autre).</summary>
internal sealed class EfMyCvImportReader(CvIaDbContext db) : IMyCvImportReader
{
    public async Task<CvImportReadModel?> Find(Guid userId, Guid importId, CancellationToken cancellationToken)
    {
        var row = await db.CvImports.AsNoTracking()
            .Where(i => i.UserId == userId && i.Id == importId)
            .Select(i => new { i.Id, i.Content })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : new CvImportReadModel(row.Id, CvDocumentJson.Deserialize(row.Content));
    }
}
/// <summary>UC-047 : une table, filtrée par le compte du jeton.</summary>
internal sealed class EfMyCvImprovementReader(CvIaDbContext db) : IMyCvImprovementReader
{
    public async Task<CvImprovementReadModel?> Find(Guid userId, Guid improvementId, CancellationToken cancellationToken)
    {
        var row = await db.CvImprovements.AsNoTracking()
            .Where(i => i.UserId == userId && i.Id == improvementId)
            .Select(i => new { i.Id, i.Sections, i.Content })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new CvImprovementReadModel(row.Id, row.Sections.Split(',', StringSplitOptions.RemoveEmptyEntries), CvDocumentJson.DeserializeMany(row.Content));
    }
}