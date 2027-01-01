namespace CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;

/// <summary>
/// UC-103 : ses alertes et les offres reçues, les plus récentes d'abord (50 au plus, gardées 30 jours). <see cref="MaxFreeOffers"/> : les
/// offres gratuites par jour, toutes alertes réunies.
/// </summary>
public sealed record JobAlertsReadModel(
    IReadOnlyList<JobAlertReadModel> Alerts, IReadOnlyList<AlertOfferReadModel> Offers, int MaxAlerts, int MaxFreeOffers);

/// <summary>
/// <see cref="ContractType"/> : cdi, cdd, internship, freelance, temporary, ou vide pour tout contrat ; <see cref="MinLevel"/> : close ou
/// very_close. <see cref="IsWaiting"/> : le pays du compte n'est pas prêt, l'alerte attend.
/// </summary>
public sealed record JobAlertReadModel(
    Guid Id, string Job, string Town, string ContractType, string MinLevel, DateTimeOffset CreatedAt, bool IsWaiting, AlertOthers Others);

/// <summary>Les autres annonces de la nuit pour cette alerte, à acheter aujourd'hui, et leur prix. 0 et 0 quand il n'y en a pas.</summary>
public sealed record AlertOthers(int Offers, int Credits);

/// <summary>
/// Une offre reçue : <see cref="Id"/> est aussi l'id de l'offre du candidat une fois ouverte (<see cref="IsOpened"/>) ;
/// <see cref="Level"/> : very_close ou close. <see cref="Url"/> et <see cref="Source"/> : vides, sauf si l'annonce est trop courte pour
/// adapter un CV.
/// </summary>
public sealed record AlertOfferReadModel(
    Guid Id, Guid AlertId, string Title, string Company, string Location, string Url, string Source, DateOnly? PostedOn, string Level,
    DateTimeOffset FoundAt, bool IsOpened);

public interface IMyJobAlertsReader
{
    Task<IReadOnlyList<JobAlertReadModel>> Alerts(Guid userId, CancellationToken cancellationToken);

    /// <summary>Les offres montrées (R4), trouvées depuis <paramref name="since"/>.</summary>
    Task<IReadOnlyList<AlertOfferReadModel>> Offers(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Le tour du jour de ce compte est fait.</summary>
    Task<bool> HasPassed(Guid userId, DateOnly day, CancellationToken cancellationToken);
}