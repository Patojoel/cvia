using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolioProject;

public sealed class DeletePortfolioProjectHandler(IPortfolioRepository portfolios, TimeProvider clock) : ICommandHandler<DeletePortfolioProjectCommand, DeletePortfolioProjectResponse>
{
    public async Task<DeletePortfolioProjectResponse> Handle(DeletePortfolioProjectCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioProjectNotFound();
        portfolio.RemoveProject(command.ProjectId, clock.GetUtcNow());
        await portfolios.Save(portfolio, cancellationToken);
        return new DeletePortfolioProjectResponse(command.ProjectId);
    }
}