using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobOffers.Commands.CorrectJobOfferSheet;

/// <summary>
/// UC-053 : corrige la fiche (R2). Une version lue périmée est un conflit (409) : le candidat relit la fiche. Encore en lecture :
/// <c>JOB_OFFER_NOT_READY</c>.
/// </summary>
public sealed class CorrectJobOfferSheetHandler(IJobOfferRepository offers) : ICommandHandler<CorrectJobOfferSheetCommand, CorrectJobOfferSheetResponse>
{
    public async Task<CorrectJobOfferSheetResponse> Handle(CorrectJobOfferSheetCommand command, CancellationToken cancellationToken)
    {
        var offer = await offers.FindOfOwner(command.UserId, command.OfferId, cancellationToken) ?? throw new JobOfferNotFound();
        if (offer.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        offer.Correct(command.Sheet);
        await offers.Save(offer, cancellationToken);
        return new CorrectJobOfferSheetResponse(offer.Id, offer.Version + 1, offer.Sheet!);
    }
}