using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCv;

/// <summary>UC-035 : le score se calcule à chaque lecture, gratuit et toujours à jour (R10). Pas de CV : 404, le front propose de le créer.</summary>
public sealed class GetMyGlobalCvHandler(IMyGlobalCvReader reader) : IQueryHandler<GetMyGlobalCvQuery, GlobalCvReadModel>
{
    public async Task<GlobalCvReadModel> Handle(GetMyGlobalCvQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var score = CvScore.Of(row.Document);
        return new GlobalCvReadModel(row.Id, row.Document, row.Version, row.UpdatedAt, new CvScoreReadModel(score.Value, score.Tips));
    }
}