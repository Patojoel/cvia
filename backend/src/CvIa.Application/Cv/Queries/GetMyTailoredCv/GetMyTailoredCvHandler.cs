using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

public sealed class GetMyTailoredCvHandler(IMyTailoredCvReader reader) : IQueryHandler<GetMyTailoredCvQuery, TailoredCvReadModel>
{
    public const string Failed = "failed";

    public async Task<TailoredCvReadModel> Handle(GetMyTailoredCvQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var status = row.Content is not null ? "ready" : row.Outcome == Failed ? "failed" : "generating";
        return new TailoredCvReadModel(
            row.Id, row.OfferId, row.Title, status, status == "failed" ? row.ErrorCode : null, row.Content?.Document, row.Content?.Language,
            row.Content?.ScoreBefore, row.Content?.ScoreAfter, row.Version, row.CreatedAt,
            status == "generating" ? row.Progress : null, row.Content?.Source?.Original, row.Content?.Source?.Changes, row.IsTranslation)
        {
            AskedLinks = row is { Content: { } content, Offer: { } offer } ? CvLinkSites.Missing(offer.AskedSites, content.Document.Links) : [],
        };
    }
}