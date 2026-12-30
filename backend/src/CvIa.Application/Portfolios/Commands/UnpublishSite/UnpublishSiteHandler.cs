using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.UnpublishSite;

/// <summary>Sans site, ou déjà retiré : rien à faire.</summary>
public sealed class UnpublishSiteHandler(IPortfolioSiteRepository sites) : ICommandHandler<UnpublishSiteCommand, UnpublishSiteResponse>
{
    public async Task<UnpublishSiteResponse> Handle(UnpublishSiteCommand command, CancellationToken cancellationToken)
    {
        var site = await sites.Find(command.UserId, cancellationToken);
        var isClosed = site is not null && site.CloseIfPublishedBy(command.PublishedBy ?? DateTimeOffset.MaxValue);
        if (isClosed)
        {
            await sites.Save(site!, cancellationToken);
        }

        return new UnpublishSiteResponse(isClosed);
    }
}