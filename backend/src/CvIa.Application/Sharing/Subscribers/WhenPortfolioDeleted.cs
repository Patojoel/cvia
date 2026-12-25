using CvIa.Application.Shared;
using CvIa.Application.Sharing.Commands.ClosePortfolioLink;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Sharing.Subscribers;

/// <summary>UC-101 : un portfolio supprimé (<c>portfolio.deleted</c>) ferme sa page publique.</summary>
public sealed class WhenPortfolioDeleted(ICommandDispatcher commands) : IIntegrationEventConsumer<PortfolioDeleted>
{
    public string Name => "sharing.close_portfolio_link";

    public Task Handle(PortfolioDeleted integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new ClosePortfolioLinkCommand(integrationEvent.UserId), cancellationToken);
}