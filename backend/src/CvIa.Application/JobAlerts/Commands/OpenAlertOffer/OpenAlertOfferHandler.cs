using CvIa.Application.JobOffers.Commands.SubmitFoundJobOffer;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobAlerts.Errors;

namespace CvIa.Application.JobAlerts.Commands.OpenAlertOffer;

/// <summary>Comme pour une offre trouvée (UC-096 R8, UC-121 R7) : la fiche déjà lue évite une relecture, la page n'est pas ouverte.</summary>
public sealed class OpenAlertOfferHandler(IJobAlertOfferRepository offers, ICommandDispatcher commands)
    : ICommandHandler<OpenAlertOfferCommand, SubmitJobOfferResponse>
{
    public async Task<SubmitJobOfferResponse> Handle(OpenAlertOfferCommand command, CancellationToken cancellationToken)
    {
        var offer = await offers.FindOfOwner(command.UserId, command.AlertOfferId, cancellationToken) ?? throw new JobAlertNotFound();
        return await commands.Send(
            new SubmitFoundJobOfferCommand(command.UserId, offer.Id, offer.Posting.ToOfferText(), offer.Posting.Url, offer.Posting.Sheet),
            cancellationToken);
    }
}