using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCvScore;

/// <summary>Le CV global se lit d'abord (404 sans CV).</summary>
public sealed class GetMyGlobalCvScoreHandler(IMyGlobalCvScoreReader reader, IQueryDispatcher queries)
    : IQueryHandler<GetMyGlobalCvScoreQuery, GlobalCvScoreReadModel>
{
    public async Task<GlobalCvScoreReadModel> Handle(GetMyGlobalCvScoreQuery query, CancellationToken cancellationToken)
    {
        var cv = await queries.Send(new GetMyGlobalCvQuery(query.UserId), cancellationToken);
        var row = await reader.Find(query.UserId, cv.Id, cancellationToken);
        var status = CvScoreStatus.Of(row, CvSourceHash.OfGlobalCv(cv.Document));
        var last = row?.Result?.Value;
        return status == CvScoreStatus.Ready
            ? new GlobalCvScoreReadModel(status, null, last!.Value(), last.Parts, last.Weaknesses)
            : new GlobalCvScoreReadModel(status, last?.Value(), null, [], []);
    }
}