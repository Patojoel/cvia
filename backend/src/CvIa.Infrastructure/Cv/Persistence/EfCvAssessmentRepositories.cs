using CvIa.Application.Cv;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>UC-094, UC-095 : un score s'insère (INSERT strict), puis change avec la <c>version</c> lue.</summary>
internal abstract class EfCvAssessmentRepository<T, TRecord>(CvIaDbContext db) : ICvAssessmentRepository<T>
    where T : class
    where TRecord : CvAssessmentRecord, new()
{
    public async Task<CvAssessment<T>?> FindOfOwner(Guid userId, Guid cvId, CancellationToken cancellationToken)
    {
        var record = await db.Set<TRecord>().SingleOrDefaultAsync(s => s.CvId == cvId && s.UserId == userId, cancellationToken);
        return record is null
            ? null
            : new CvAssessment<T>(
                record.CvId, record.UserId, record.JobId, record.SourceHash, record.RequestedAt,
                record.Result is null ? null : TailoringJson.Score<Assessed<T>>(record.Result), record.Version);
    }

    public Task Save(CvAssessment<T> assessment, CancellationToken cancellationToken)
    {
        TRecord record;
        if (assessment.IsNew)
        {
            record = new TRecord { CvId = assessment.Id, UserId = assessment.UserId };
            db.Set<TRecord>().Add(record);
        }
        else
        {
            record = db.Set<TRecord>().Local.Single(s => s.CvId == assessment.Id);
            db.Entry(record).Property(s => s.Version).OriginalValue = assessment.Version;
            record.Version = assessment.Version + 1;
        }

        record.JobId = assessment.JobId;
        record.SourceHash = assessment.SourceHash;
        record.RequestedAt = assessment.RequestedAt;
        record.Result = assessment.Result is { } result ? TailoringJson.SerializeScore(result) : null;
        return Task.CompletedTask;
    }
}

internal sealed class EfTailoredCvScoreRepository(CvIaDbContext db) : EfCvAssessmentRepository<TailoredCvScore, TailoredCvScoreRecord>(db);

internal sealed class EfGlobalCvScoreRepository(CvIaDbContext db) : EfCvAssessmentRepository<CvQuality, GlobalCvScoreRecord>(db);

/// <summary>UC-094 R1 : deux tâches de la même offre peuvent lire sa grille en même temps ; la dernière écrite gagne.</summary>
internal sealed class EfOfferGridRepository(CvIaDbContext db) : IOfferGridRepository
{
    public async Task<Assessed<OfferGrid>?> FindOfOwner(Guid userId, Guid offerId, CancellationToken cancellationToken)
    {
        var record = await db.OfferGrids.AsNoTracking().SingleOrDefaultAsync(g => g.OfferId == offerId && g.UserId == userId, cancellationToken);
        return record is null ? null : new Assessed<OfferGrid>(record.SheetHash, TailoringJson.Score<OfferGrid>(record.Grid));
    }

    public Task Save(Guid userId, Guid offerId, Assessed<OfferGrid> grid, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO offer_grids (offer_id, user_id, sheet_hash, grid, read_at)
            VALUES ({offerId}, {userId}, {grid.SourceHash}, {TailoringJson.SerializeScore(grid.Value)}::jsonb, {now})
            ON CONFLICT (offer_id) DO UPDATE
                SET sheet_hash = excluded.sheet_hash, grid = excluded.grid, read_at = excluded.read_at
                WHERE offer_grids.user_id = excluded.user_id
            """, cancellationToken);
}