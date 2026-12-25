using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.ListMyTailoredCvUpdates;

/// <summary>UC-067 R1 : sans CV global, rien à reporter ; sinon les CV adaptés que <see cref="TailoredCvRules.Refresh"/> changerait.</summary>
public sealed class ListMyTailoredCvUpdatesHandler(IMyTailoredCvDocumentsReader reader, IQueryDispatcher queries)
    : IQueryHandler<ListMyTailoredCvUpdatesQuery, IReadOnlyList<TailoredCvSummary>>
{
    public async Task<IReadOnlyList<TailoredCvSummary>> Handle(ListMyTailoredCvUpdatesQuery query, CancellationToken cancellationToken)
    {
        CvDocument global;
        try
        {
            global = (await queries.Send(new GetMyGlobalCvQuery(query.UserId), cancellationToken)).Document;
        }
        catch (GlobalCvNotFound)
        {
            return [];
        }

        var tailored = await reader.List(query.UserId, cancellationToken);
        return tailored.Where(cv => TailoredCvRules.NeedsRefresh(global, cv.Document, cv.Original))
            .Select(cv => new TailoredCvSummary(cv.Id, cv.OfferId, cv.Title, "ready", cv.ScoreAfter, cv.CreatedAt, cv.Language, IsTranslation: false))
            .ToList();
    }
}