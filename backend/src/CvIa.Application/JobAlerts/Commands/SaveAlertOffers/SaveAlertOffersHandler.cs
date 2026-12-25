using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;

namespace CvIa.Application.JobAlerts.Commands.SaveAlertOffers;

/// <summary>Une alerte supprimée pendant la comparaison ne reçoit plus rien.</summary>
public sealed class SaveAlertOffersHandler(IJobAlertRepository alerts, IJobAlertOfferRepository offers)
    : ICommandHandler<SaveAlertOffersCommand, SaveAlertOffersResponse>
{
    public async Task<SaveAlertOffersResponse> Handle(SaveAlertOffersCommand command, CancellationToken cancellationToken)
    {
        var open = (await alerts.ListOfOwner(command.UserId, cancellationToken)).Select(alert => alert.Id).ToHashSet();
        var kept = command.Offers.Where(offer => offer.UserId == command.UserId && open.Contains(offer.AlertId)).ToList();
        await offers.Add(kept, cancellationToken);
        return new SaveAlertOffersResponse(kept.Count);
    }
}