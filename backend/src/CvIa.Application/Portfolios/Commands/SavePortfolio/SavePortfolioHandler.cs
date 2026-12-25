using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.SavePortfolio;

public sealed class SavePortfolioHandler(IPortfolioRepository portfolios, TimeProvider clock) : ICommandHandler<SavePortfolioCommand, SavePortfolioResponse>
{
    public async Task<SavePortfolioResponse> Handle(SavePortfolioCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? Portfolio.Create(command.UserId, clock.GetUtcNow());
        portfolio.Present(command.Template, command.Intro, clock.GetUtcNow());
        await portfolios.Save(portfolio, cancellationToken);
        return new SavePortfolioResponse(portfolio.Projects.Count);
    }
}