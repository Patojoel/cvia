using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCvScore;

/// <summary>Le CV adapté se lit d'abord (404 si absent ou d'un autre compte, 422 s'il n'est pas prêt), puis sa fiche d'offre.</summary>
public sealed class GetMyTailoredCvScoreHandler(IMyTailoredCvScoreReader reader, IQueryDispatcher queries)
    : IQueryHandler<GetMyTailoredCvScoreQuery, TailoredCvScoreReadModel>
{
    public async Task<TailoredCvScoreReadModel> Handle(GetMyTailoredCvScoreQuery query, CancellationToken cancellationToken)
    {
        var cv = await queries.Send(new GetMyTailoredCvQuery(query.UserId, query.TailoredCvId), cancellationToken);
        var document = cv.Document ?? throw new TailoredCvNotReady();
        var sheet = await OfferSheets.SheetOf(queries, query.UserId, cv.OfferId, cancellationToken);
        var row = await reader.Find(query.UserId, query.TailoredCvId, cancellationToken);
        var status = CvScoreStatus.Of(row, CvSourceHash.OfTailoredCv(sheet, document));
        var last = row?.Result?.Value;
        return status == CvScoreStatus.Ready
            ? new TailoredCvScoreReadModel(status, null, last!.Before is { } before ? OfferScoreReadModel.Of(before) : null, OfferScoreReadModel.Of(last.After))
            : new TailoredCvScoreReadModel(status, last?.After.Value(), null, null);
    }
}