using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolioImage;

public sealed class DeletePortfolioImageHandler(IPortfolioRepository portfolios, TimeProvider clock) : ICommandHandler<DeletePortfolioImageCommand, DeletePortfolioImageResponse>
{
    public async Task<DeletePortfolioImageResponse> Handle(DeletePortfolioImageCommand command, CancellationToken cancellationToken)
    {
        var portfolio = await portfolios.Find(command.UserId, cancellationToken) ?? throw new PortfolioProjectNotFound();
        portfolio.RemoveImage(command.ProjectId, command.ImageId, clock.GetUtcNow());
        await portfolios.Save(portfolio, cancellationToken);
        return new DeletePortfolioImageResponse(command.ImageId);
    }
}