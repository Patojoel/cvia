using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolio;

/// <summary>Le portfolio, ses projets, ses images et les descriptions proposées partent ensemble ; le site se retire dans le même temps.</summary>
public sealed class DeletePortfolioHandler(
    IPortfolioRepository portfolios, IProjectDescriptionRepository descriptions, IPortfolioSiteRepository sites)
    : ICommandHandler<DeletePortfolioCommand, DeletePortfolioResponse>
{
    public async Task<DeletePortfolioResponse> Handle(DeletePortfolioCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioNotFound();
        if (await sites.Find(command.UserId, cancellationToken) is { IsOnline: true } site)
        {
            site.Unpublish();
            await sites.Save(site, cancellationToken);
        }

        await descriptions.DeleteAll(command.UserId, cancellationToken);
        await portfolios.Delete(portfolio, cancellationToken);
        return new DeletePortfolioResponse(portfolio.UserId);
    }
}