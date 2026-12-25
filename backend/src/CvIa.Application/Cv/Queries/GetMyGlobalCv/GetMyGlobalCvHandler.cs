using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCv;

/// <summary>UC-035 : le CV global. Pas de CV : 404, le front propose de le créer. Son score se lit à part (UC-095).</summary>
public sealed class GetMyGlobalCvHandler(IMyGlobalCvReader reader) : IQueryHandler<GetMyGlobalCvQuery, GlobalCvReadModel>
{
    public async Task<GlobalCvReadModel> Handle(GetMyGlobalCvQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        return new GlobalCvReadModel(row.Id, row.Document, row.Version, row.UpdatedAt);
    }
}