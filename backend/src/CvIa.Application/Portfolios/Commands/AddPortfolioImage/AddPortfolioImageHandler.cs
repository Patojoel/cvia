using CvIa.Application.Portfolios.Commands.SavePortfolioImage;
using CvIa.Application.Portfolios.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.AddPortfolioImage;

/// <summary>UC-101 R5 : l'image est refaite en WebP, sans ses données cachées (lieu, appareil), seulement si elle a sa place.</summary>
public sealed class AddPortfolioImageHandler(IPortfolioRepository portfolios, IPortfolioImages images, ICommandDispatcher commands) : ICommandHandler<AddPortfolioImageCommand, AddPortfolioImageResponse>
{
    public async Task<AddPortfolioImageResponse> Handle(AddPortfolioImageCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioProjectNotFound();
        if (portfolio.Expects(command.ProjectId, command.ImageId))
        {
            var picture = await images.ToWebP(command.Content, cancellationToken);
            await commands.Send(new SavePortfolioImageCommand(command.UserId, command.ProjectId, command.ImageId, picture), cancellationToken);
        }

        return new AddPortfolioImageResponse(command.ImageId);
    }
}