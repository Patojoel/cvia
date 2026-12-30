using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolioProject;

public sealed class DeletePortfolioProjectHandler(IPortfolioRepository portfolios, IPortfolioSiteRepository sites, TimeProvider clock)
    : ICommandHandler<DeletePortfolioProjectCommand, DeletePortfolioProjectResponse>
{
    public async Task<DeletePortfolioProjectResponse> Handle(DeletePortfolioProjectCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioProjectNotFound();
        portfolio.RemoveProject(command.ProjectId, clock.GetUtcNow());
        await portfolios.Save(portfolio, cancellationToken);

        // UC-110 R4 : le dernier projet retiré, le site se retire avec lui.
        if (await sites.Find(command.UserId, cancellationToken) is { } site && site.CloseIfNothingToShow(portfolio))
        {
            await sites.Save(site, cancellationToken);
        }

        return new DeletePortfolioProjectResponse(command.ProjectId);
    }
}