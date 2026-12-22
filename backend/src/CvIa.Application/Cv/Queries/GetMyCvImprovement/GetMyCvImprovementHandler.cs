using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyCvImprovement;

/// <summary>Absente, pas encore prête ou d'un autre compte : 404.</summary>
public sealed class GetMyCvImprovementHandler(IMyCvImprovementReader reader) : IQueryHandler<GetMyCvImprovementQuery, CvImprovementReadModel>
{
    public async Task<CvImprovementReadModel> Handle(GetMyCvImprovementQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, query.ImprovementId, cancellationToken) ?? throw new CvImprovementNotFound();
}