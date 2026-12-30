using CvIa.Application.Cv.Queries.HasGlobalCv;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.PublishSite;

public sealed class PublishSiteHandler(
    IPortfolioRepository portfolios, IPortfolioSiteRepository sites, IQueryDispatcher queries, TimeProvider clock)
    : ICommandHandler<PublishSiteCommand, PublishSiteResponse>
{
    public async Task<PublishSiteResponse> Handle(PublishSiteCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken);
        var site = await sites.Find(command.UserId, cancellationToken) ?? PortfolioSite.Create(command.UserId);
        var hasGlobalCv = await queries.Send(new HasGlobalCvQuery(command.UserId), cancellationToken);
        site.Publish(command.Publication, portfolio, hasGlobalCv, clock.GetUtcNow());

        // Enregistrer aussi le portfolio avance sa version : le retrait simultané du dernier projet fait alors rejouer l'une des deux commandes.
        await portfolios.Save(portfolio!, cancellationToken);
        await sites.Save(site, cancellationToken);
        return new PublishSiteResponse(site.Address, site.IsOnline);
    }
}