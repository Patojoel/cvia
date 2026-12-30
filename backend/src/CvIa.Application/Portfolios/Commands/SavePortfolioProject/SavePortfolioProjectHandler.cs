using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.SavePortfolioProject;

public sealed class SavePortfolioProjectHandler(IPortfolioRepository portfolios, TimeProvider clock) : ICommandHandler<SavePortfolioProjectCommand, SavePortfolioProjectResponse>
{
    public async Task<SavePortfolioProjectResponse> Handle(SavePortfolioProjectCommand command, CancellationToken cancellationToken)
    {
        var project = PortfolioProject.Of(command.ProjectId, command.Title, command.Role, command.Description, command.Links)
            .WithFacts(command.Year, command.Place);
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? Portfolio.Create(command.UserId, clock.GetUtcNow());
        portfolio.SaveProject(project, clock.GetUtcNow());
        await portfolios.Save(portfolio, cancellationToken);
        return new SavePortfolioProjectResponse(project.Id);
    }
}