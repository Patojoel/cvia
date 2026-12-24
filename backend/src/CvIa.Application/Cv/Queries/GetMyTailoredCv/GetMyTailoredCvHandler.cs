using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

/// <summary>Les compétences manquantes se recalculent sur la fiche du moment (corrigée ou non).</summary>
public sealed class GetMyTailoredCvHandler(IMyTailoredCvReader reader, IQueryDispatcher queries)
    : IQueryHandler<GetMyTailoredCvQuery, TailoredCvReadModel>
{
    public const string Failed = "failed";

    public async Task<TailoredCvReadModel> Handle(GetMyTailoredCvQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var status = row.Content is not null ? "ready" : row.Outcome == Failed ? "failed" : "generating";
        IReadOnlyList<string> missing = [];
        if (row.Content is { } content)
        {
            var offer = await queries.Send(new GetMyJobOfferQuery(query.UserId, row.OfferId), cancellationToken);
            if (offer.Sheet is { } sheet)
            {
                missing = JobOfferMatch.Compute(sheet, JobOffers.Queries.GetMyJobOfferMatch.GetMyJobOfferMatchHandler.TextOf(content.Document)).Missing;
            }
        }

        return new TailoredCvReadModel(
            row.Id, row.OfferId, row.Title, status, status == "failed" ? row.ErrorCode : null, row.Content?.Document, row.Content?.Language,
            row.Content?.ScoreBefore, row.Content?.ScoreAfter, missing, row.Version, row.CreatedAt,
            status == "generating" ? row.Progress : null, row.Content?.Source?.Original, row.Content?.Source?.Changes);
    }
}