using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolio;

/// <summary>Le portfolio, ses projets, ses images et les descriptions proposées partent ensemble ; sa page publique se ferme ensuite.</summary>
public sealed class DeletePortfolioHandler(IPortfolioRepository portfolios, IProjectDescriptionRepository descriptions, TimeProvider clock)
    : ICommandHandler<DeletePortfolioCommand, DeletePortfolioResponse>
{
    public async Task<DeletePortfolioResponse> Handle(DeletePortfolioCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioNotFound();
        portfolio.Delete(clock.GetUtcNow());
        await descriptions.DeleteAll(command.UserId, cancellationToken);
        await portfolios.Delete(portfolio, cancellationToken);
        return new DeletePortfolioResponse(portfolio.UserId);
    }
}