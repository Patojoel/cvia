using CvIa.Domain.Shared;

namespace CvIa.Domain.Portfolios;

/// <summary>UC-101 : le candidat a supprimé son portfolio. <c>Sharing</c> ferme sa page publique.</summary>
public sealed record PortfolioDeleted(Guid UserId, DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "portfolio.deleted";

    public string Type => EventType;
}