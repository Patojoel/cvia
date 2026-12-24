using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyOfferComparison;

/// <summary>UC-068 : l'offre se lit d'abord (404 si absente ou d'un autre compte, 422 en lecture), puis le CV global (404 sans CV).</summary>
public sealed class GetMyOfferComparisonHandler(IMyOfferComparisonReader reader, IQueryDispatcher queries)
    : IQueryHandler<GetMyOfferComparisonQuery, OfferComparisonReadModel>
{
    public async Task<OfferComparisonReadModel> Handle(GetMyOfferComparisonQuery query, CancellationToken cancellationToken)
    {
        var sheet = await TailoredCvScores.SheetOf(queries, query.UserId, query.OfferId, cancellationToken);
        var cv = (await queries.Send(new GetMyGlobalCvQuery(query.UserId), cancellationToken)).Document;
        var places = cv.Experiences.Select(job => job.Company).Where(company => company.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var row = await reader.Find(query.UserId, query.OfferId, cancellationToken);
        var status = row is null ? "none"
            : row.SourceHash != OfferComparisonSource.HashOf(sheet, cv) ? "outdated"
            : row.Demands is not null ? "ready"
            : row.Outcome is null ? "comparing" : "failed";
        var demands = status == "ready" ? row!.Demands! : [];
        return new OfferComparisonReadModel(status, demands, row?.Answers ?? [], places, OfferComparisonRules.IsFar(demands));
    }
}