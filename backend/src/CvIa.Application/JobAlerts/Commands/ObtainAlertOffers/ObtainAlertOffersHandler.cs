using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobAlerts.Errors;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobAlerts.Commands.ObtainAlertOffers;

/// <summary>
/// Un achat comme un autre (même prix, mêmes limites, même tri), limité aux annonces que l'alerte compte. Elles sont lues sous le verrou du
/// compte.
/// </summary>
public sealed class ObtainAlertOffersHandler(
    IJobAlertRepository alerts,
    IJobSearchRepository searches,
    AlertNight night,
    IQueryDispatcher queries,
    ICommandDispatcher commands)
    : ICommandHandler<ObtainAlertOffersCommand, ObtainOffersResponse>
{
    public async Task<ObtainOffersResponse> Handle(ObtainAlertOffersCommand command, CancellationToken cancellationToken)
    {
        await searches.LockAccount(command.UserId, cancellationToken);
        var mine = await alerts.ListOfOwner(command.UserId, cancellationToken);
        var alert = mine.SingleOrDefault(a => a.Id == command.AlertId) ?? throw new JobAlertNotFound();
        var me = await queries.Send(new GetMeQuery(command.UserId), cancellationToken);
        var others = await night.Others(command.UserId, mine.Select(a => (a.Id, a.Criteria)), me.CountryCode, cancellationToken);
        var query = new JobSearchQuery(alert.Criteria.Job, alert.Criteria.Town, me.CountryCode, me.UiLanguage, TailoredCvId: null)
        {
            Offers = command.Offers,
        };
        return await commands.Send(
            new ObtainOffersCommand(command.UserId, command.SearchId, command.IdempotencyKey, query, IsElsewhere: false)
            {
                OnlyPostings = [.. others.Where(p => p.Alerts[0].Id == alert.Id).Select(p => p.Id)],
            },
            cancellationToken);
    }
}