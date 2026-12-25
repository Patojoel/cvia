using CvIa.Application.Cv;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Readers;

/// <summary>Le contenu d'un CV du candidat : une table à la fois, filtrée par le compte du jeton.</summary>
internal sealed class EfJobSearchCvReader(CvIaDbContext db) : IJobSearchCvReader
{
    public async Task<CvDocument?> Find(Guid userId, Guid? tailoredCvId, CancellationToken cancellationToken)
    {
        var content = tailoredCvId is { } id
            ? await db.TailoredCvContents.AsNoTracking()
                .Where(c => c.TailoredCvId == id && c.UserId == userId).Select(c => c.Document).SingleOrDefaultAsync(cancellationToken)
            : await db.GlobalCvs.AsNoTracking().Where(c => c.UserId == userId).Select(c => c.Content).SingleOrDefaultAsync(cancellationToken);
        return content is null ? null : CvDocumentJson.Deserialize(content);
    }
}