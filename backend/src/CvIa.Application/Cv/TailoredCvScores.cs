using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.JobOffers.Queries.GetMyJobOfferMatch;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.Cv;

/// <summary>CVA-03 : le score d'un document sur la fiche de l'offre du moment (corrigée ou non).</summary>
public static class TailoredCvScores
{
    public static async Task<JobOfferSheet> SheetOf(IQueryDispatcher queries, Guid userId, Guid offerId, CancellationToken cancellationToken)
    {
        var offer = await queries.Send(new GetMyJobOfferQuery(userId, offerId), cancellationToken);
        return offer.Sheet ?? throw new JobOfferNotReady();
    }

    public static int Of(JobOfferSheet sheet, CvDocument document) =>
        JobOfferMatch.Compute(sheet, GetMyJobOfferMatchHandler.TextOf(document)).Score;

    public static async Task<int> Of(IQueryDispatcher queries, Guid userId, Guid offerId, CvDocument document, CancellationToken cancellationToken) =>
        Of(await SheetOf(queries, userId, offerId, cancellationToken), document);
}