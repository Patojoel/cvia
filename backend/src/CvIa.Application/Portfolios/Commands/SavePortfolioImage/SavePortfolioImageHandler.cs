using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.SavePortfolioImage;

/// <summary>UC-101 R5 : le projet a pu changer pendant que l'image était refaite, sa place est donc vérifiée de nouveau.</summary>
public sealed class SavePortfolioImageHandler(IPortfolioRepository portfolios, TimeProvider clock) : ICommandHandler<SavePortfolioImageCommand, SavePortfolioImageResponse>
{
    public async Task<SavePortfolioImageResponse> Handle(SavePortfolioImageCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioProjectNotFound();
        portfolio.AddImage(command.ProjectId, command.ImageId, command.Picture, clock.GetUtcNow());
        await portfolios.Save(portfolio, cancellationToken);
        return new SavePortfolioImageResponse(command.ImageId);
    }
}