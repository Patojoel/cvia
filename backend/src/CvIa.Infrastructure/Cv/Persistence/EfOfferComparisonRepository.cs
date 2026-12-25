using CvIa.Application.Cv;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>Une comparaison s'insère (INSERT strict), puis change avec la <c>version</c> lue ; ses réponses suivent l'agrégat.</summary>
internal sealed class EfOfferComparisonRepository(CvIaDbContext db) : IOfferComparisonRepository
{
    public async Task<OfferComparison?> FindOfOwner(Guid userId, Guid offerId, CancellationToken cancellationToken)
    {
        var record = await db.OfferComparisons.SingleOrDefaultAsync(c => c.OfferId == offerId && c.UserId == userId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var answers = await db.OfferAnswers.Where(a => a.OfferId == offerId && a.UserId == userId).ToListAsync(cancellationToken);
        return OfferComparison.Restore(
            record.OfferId, record.UserId, record.JobId, record.SourceHash, record.RequestedAt,
            record.Score is null ? null : TailoringJson.Score<OfferScore>(record.Score),
            answers.OrderBy(a => a.AnsweredAt).Select(a => new OfferAnswer(a.Demand, a.Level, a.Place, a.Statement, a.AnsweredAt)),
            record.Version);
    }

    public Task Save(OfferComparison comparison, CancellationToken cancellationToken)
    {
        OfferComparisonRecord record;
        if (comparison.IsNew)
        {
            record = new OfferComparisonRecord { OfferId = comparison.Id, UserId = comparison.UserId };
            db.OfferComparisons.Add(record);
        }
        else
        {
            record = db.OfferComparisons.Local.Single(c => c.OfferId == comparison.Id);
            db.Entry(record).Property(c => c.Version).OriginalValue = comparison.Version;
            record.Version = comparison.Version + 1;
        }

        record.JobId = comparison.JobId;
        record.SourceHash = comparison.SourceHash;
        record.Score = comparison.Score is { } score ? TailoringJson.SerializeScore(score) : null;
        record.RequestedAt = comparison.RequestedAt;
        foreach (var answer in comparison.Answers)
        {
            var row = db.OfferAnswers.Local.SingleOrDefault(a => a.OfferId == comparison.Id && a.Demand == answer.Demand);
            if (row is null)
            {
                row = new OfferAnswerRecord { OfferId = comparison.Id, Demand = answer.Demand, UserId = comparison.UserId };
                db.OfferAnswers.Add(row);
            }

            row.Level = answer.Level;
            row.Place = answer.Place;
            row.Statement = answer.Statement;
            row.AnsweredAt = answer.AnsweredAt;
        }

        return Task.CompletedTask;
    }

    public async Task DeleteOfOwner(Guid userId, CancellationToken cancellationToken)
    {
        var records = await db.OfferComparisons.Where(c => c.UserId == userId).ToListAsync(cancellationToken);
        db.OfferComparisons.RemoveRange(records);
    }
}