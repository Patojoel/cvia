using CvIa.Application.Portfolios.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.AddPortfolioImage;

/// <summary>UC-101 R5 : l'image est refaite en WebP, sans ses données cachées (lieu, appareil), seulement si elle a sa place.</summary>
public sealed class AddPortfolioImageHandler(IPortfolioRepository portfolios, IPortfolioImages images, TimeProvider clock) : ICommandHandler<AddPortfolioImageCommand, AddPortfolioImageResponse>
{
    public async Task<AddPortfolioImageResponse> Handle(AddPortfolioImageCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioProjectNotFound();
        if (portfolio.Expects(command.ProjectId, command.ImageId))
        {
            var webp = await images.ToWebP(command.Content, cancellationToken);
            portfolio.AddImage(command.ProjectId, command.ImageId, webp, clock.GetUtcNow());
            await portfolios.Save(portfolio, cancellationToken);
        }

        return new AddPortfolioImageResponse(command.ImageId);
    }
}