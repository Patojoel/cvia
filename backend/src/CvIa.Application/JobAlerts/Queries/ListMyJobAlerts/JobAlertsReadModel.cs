namespace CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;

/// <summary>UC-103 : ses alertes et les offres reçues, les plus récentes d'abord (50 au plus, gardées 30 jours).</summary>
public sealed record JobAlertsReadModel(IReadOnlyList<JobAlertReadModel> Alerts, IReadOnlyList<AlertOfferReadModel> Offers, int MaxAlerts);

/// <summary>
/// <see cref="ContractType"/> : cdi, cdd, internship, freelance, temporary, ou vide pour tout contrat ; <see cref="MinLevel"/> : close ou
/// very_close.
/// </summary>
public sealed record JobAlertReadModel(Guid Id, string Job, string Town, string ContractType, string MinLevel, DateTimeOffset CreatedAt);

/// <summary>
/// Une offre reçue : <see cref="Id"/> est aussi l'id de l'offre du candidat une fois ouverte (<see cref="IsOpened"/>) ;
/// <see cref="Level"/> : very_close ou close.
/// </summary>
public sealed record AlertOfferReadModel(
    Guid Id, Guid AlertId, string Title, string Company, string Location, string Url, string Source, DateOnly? PostedOn, string Level,
    DateTimeOffset FoundAt, bool IsOpened);

public interface IMyJobAlertsReader
{
    Task<IReadOnlyList<JobAlertReadModel>> Alerts(Guid userId, CancellationToken cancellationToken);

    /// <summary>Les offres montrées (R4), trouvées depuis <paramref name="since"/>.</summary>
    Task<IReadOnlyList<AlertOfferReadModel>> Offers(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);
}