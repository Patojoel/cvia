using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.JobApplications.Commands.HideOffer;

public sealed class HideOfferHandler(IHiddenOfferRepository hidden, TimeProvider clock) : ICommandHandler<HideOfferCommand, HideOfferResponse>
{
    public async Task<HideOfferResponse> Handle(HideOfferCommand command, CancellationToken cancellationToken)
    {
        if (!await hidden.IsMine(command.UserId, command.OfferId, cancellationToken))
        {
            throw new JobOfferNotFound();
        }

        await hidden.Hide(command.UserId, command.OfferId, clock.GetUtcNow(), cancellationToken);
        return new HideOfferResponse(command.OfferId);
    }
}