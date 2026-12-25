using CvIa.Application.JobOffers.Queries.GetMyJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.Cv;

/// <summary>La fiche d'une offre du candidat, corrigée ou non : 404 si elle est absente ou d'un autre compte, 422 si elle est encore en lecture.</summary>
public static class OfferSheets
{
    public static async Task<JobOfferSheet> SheetOf(IQueryDispatcher queries, Guid userId, Guid offerId, CancellationToken cancellationToken)
    {
        var offer = await queries.Send(new GetMyJobOfferQuery(userId, offerId), cancellationToken);
        return offer.Sheet ?? throw new JobOfferNotReady();
    }

    /// <summary>La fiche de l'offre que vise un CV ; UC-097 R5 : la traduction du CV global n'en vise aucune.</summary>
    public static Task<JobOfferSheet> SheetOf(IQueryDispatcher queries, Guid userId, Guid? offerId, CancellationToken cancellationToken) =>
        SheetOf(queries, userId, offerId ?? throw new TailoredCvWithoutOffer(), cancellationToken);
}