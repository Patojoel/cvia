namespace CvIa.Application.Notifications.Ports;

/// <summary>Une offre du candidat, pas encore envoyée, avec sa date limite.</summary>
public sealed record DeadlineOffer(Guid OfferId, string Title, string Company, DateOnly Deadline);

public interface IDeadlineOffersReader
{
    /// <summary>UC-104 : les offres sans candidature dont la date limite est entre ces deux jours, compris ; la plus proche d'abord.</summary>
    Task<IReadOnlyList<DeadlineOffer>> Between(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);
}